#!/usr/bin/env bash
# Architecture/import gate: Domain and Application stay free of EF Core,
# SQLite, ASP.NET, Web and Infrastructure imports; ORM/framework types stay
# in Infrastructure, Web/composition and tests.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
fail=0

for dir in src/Domain src/Application; do
  while IFS= read -r file; do
    if grep -nE 'using[[:space:]]+(Microsoft\.EntityFrameworkCore|Microsoft\.Data\.Sqlite|Microsoft\.AspNetCore|Infrastructure|Web)([.;[:space:]]|$)|namespace[[:space:]]+(Infrastructure|Web)([.;[:space:]]|$)' "$file" >/dev/null; then
      grep -nE 'using[[:space:]]+(Microsoft\.EntityFrameworkCore|Microsoft\.Data\.Sqlite|Microsoft\.AspNetCore|Infrastructure|Web)([.;[:space:]]|$)|namespace[[:space:]]+(Infrastructure|Web)([.;[:space:]]|$)' "$file" >&2
      fail=1
    fi
  done < <(find "$dir" -name '*.cs' -type f | sort)
done

for project in src/Domain/Domain.csproj src/Application/Application.csproj; do
  if grep -nE 'PackageReference[[:space:]]+Include="(Microsoft\.EntityFrameworkCore|Microsoft\.Data\.Sqlite|Microsoft\.AspNetCore|Serilog)|ProjectReference[[:space:]]+Include="\.\./(Infrastructure|Web)' "$project" >/dev/null; then
    echo "$project references a forbidden package or project" >&2
    fail=1
  fi
done

if grep -rnE 'CatalogDbContext|CatalogItemRow|EfCatalogStore|DbContext' src/Domain src/Application --include='*.cs' >/dev/null; then
  echo "ORM types leaked into Domain or Application" >&2
  fail=1
fi

if [ "$fail" -eq 0 ]; then
  echo "architecture check: ok"
fi
exit "$fail"
