using System.Globalization;
using Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Pages.Items;

// New item form screen: blank entry with the idempotency key, inline errors
// plus an error summary that takes focus on invalid submit, retained input
// across failures, and Post/Redirect/Get with server-side duplicate
// suppression on success.
public sealed class CreateModel : PageModel
{
    private readonly CreateItem _createItem;
    private readonly FormIdempotency _idempotency;

    public CreateModel(CreateItem createItem, FormIdempotency idempotency)
    {
        _createItem = createItem;
        _idempotency = idempotency;
    }

    [BindProperty]
    public string? Name { get; set; }

    [BindProperty]
    public string? PriceTicks { get; set; }

    [BindProperty]
    public string? IdempotencyKey { get; set; }

    public string? NameError { get; private set; }

    public string? PriceTicksError { get; private set; }

    public string? SaveError { get; private set; }

    public bool ShowSummary => NameError is not null || PriceTicksError is not null || SaveError is not null;

    public List<FormFieldError> SummaryErrors { get; } = new();

    public void OnGet()
    {
        IdempotencyKey = Guid.NewGuid().ToString("N");
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        IdempotencyKey ??= string.Empty;
        var guarded = !string.IsNullOrEmpty(IdempotencyKey);
        if (guarded && !_idempotency.TryReserve(IdempotencyKey))
        {
            return RedirectToPage("Index");
        }

        if (string.IsNullOrEmpty(Name))
        {
            NameError = "Enter a name.";
        }
        else if (Name.Length > 200)
        {
            NameError = "Name must be 200 characters or fewer.";
        }

        long priceTicks = 0;
        if (string.IsNullOrEmpty(PriceTicks))
        {
            PriceTicksError = "Enter a price in ticks.";
        }
        else if (!long.TryParse(PriceTicks, NumberStyles.Integer, CultureInfo.InvariantCulture, out priceTicks))
        {
            PriceTicksError = "Price must be a whole number.";
        }
        else if (priceTicks < 0)
        {
            PriceTicksError = "Price must be 0 or more.";
        }

        if (ShowSummary)
        {
            BuildSummary();
            if (guarded)
            {
                _idempotency.Release(IdempotencyKey);
            }

            return Page();
        }

        var result = await _createItem.ExecuteAsync(new CreateItemRequest(Name!, priceTicks), DateTimeOffset.UtcNow, cancellationToken);
        if (result is CreateItemResult.Created created)
        {
            return RedirectToPage("Index", new { created = created.Item.Id });
        }

        // Any non-created outcome is a save error. Rejected cannot arrive
        // here: the page checks above reject every input the domain rejects
        // (empty or over-200-character names; missing, non-integer or
        // negative prices), whitespace-only names are normalized to empty
        // first (FormPost_BlankName_NormalizedToEmptyError), and CreatedAt is
        // UtcNow. StoreFailed is pinned by BrokenStore_FormPost_ShowsSaveError.
        SaveError = "Saving failed. Try again.";
        BuildSummary();
        if (guarded)
        {
            _idempotency.Release(IdempotencyKey);
        }

        return Page();
    }

    private void BuildSummary()
    {
        // No Clear: a page model serves one request and each OnPost path
        // calls BuildSummary at most once, so the list is always fresh.
        if (NameError is not null)
        {
            SummaryErrors.Add(new FormFieldError("Name", NameError));
        }

        if (PriceTicksError is not null)
        {
            SummaryErrors.Add(new FormFieldError("PriceTicks", PriceTicksError));
        }

        if (SaveError is not null)
        {
            SummaryErrors.Add(new FormFieldError("save-button", SaveError));
        }
    }
}

// One entry of the error summary: the message and the id of the control or
// anchor the summary link targets.
public sealed record FormFieldError(string FieldId, string Message);
