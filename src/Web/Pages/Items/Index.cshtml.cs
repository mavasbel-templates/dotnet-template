using Application;
using Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Pages.Items;

// Catalog list screen: heading, service health badge, item table or empty
// state, and a load-error region with retry. Failed loads render the retry
// copy, never a blank failure.
public sealed class IndexModel : PageModel
{
    private readonly ListItems _listItems;

    public IndexModel(ListItems listItems)
    {
        _listItems = listItems;
    }

    public IReadOnlyList<CatalogItem> Items { get; private set; } = Array.Empty<CatalogItem>();

    public bool LoadFailed { get; private set; }

    [BindProperty(SupportsGet = true, Name = "created")]
    public int? CreatedId { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await _listItems.ExecuteAsync(DateTimeOffset.UtcNow, cancellationToken);
        if (result is ListItemsResult.Listed listed)
        {
            Items = listed.Items;
        }
        else
        {
            LoadFailed = true;
        }
    }
}
