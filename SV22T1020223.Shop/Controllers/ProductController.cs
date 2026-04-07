using Microsoft.AspNetCore.Mvc;
using SV22T1020223.BusinessLayers;
using SV22T1020223.Models.Catalog;
using SV22T1020223.Models.Common;

namespace SV22T1020223.Shop.Controllers
{
    public class ProductController : Controller
    {
        public async Task<IActionResult> Search(ProductSearchInput? input)
        {
            if (input == null)
            {
                input = new ProductSearchInput
                {
                    Page = 1,
                    PageSize = AppCodes.ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            else
            {
                if (input.Page < 1) input.Page = 1;
                if (input.PageSize <= 0) input.PageSize = AppCodes.ApplicationContext.PageSize;
            }

            ViewBag.SearchInput = input;
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 500,
                SearchValue = ""
            });

            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var p = await CatalogDataService.GetProductAsync(id);
            if (p == null)
                return NotFound();
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            return View(p);
        }
    }
}
