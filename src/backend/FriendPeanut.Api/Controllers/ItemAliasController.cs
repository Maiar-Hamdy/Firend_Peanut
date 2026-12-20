using System; using System.Threading; using System.Threading.Tasks; using Microsoft.AspNetCore.Mvc; using Microsoft.AspNetCore.Authorization; using FriendPeanut.Application.Services; using FriendPeanut.Application.Authorization;
namespace FriendPeanut.Api.Controllers {
    [ApiController, Route("api/v1/item-aliases"), Authorize]
    public class ItemAliasController : ControllerBase {
        private readonly IItemService _itemService;
        public ItemAliasController(IItemService itemService) => _itemService = itemService;
        [HttpGet("search"), Authorize(Policy = PermissionCatalog.StockView)]
        public async Task<IActionResult> Search([FromQuery] string alias, CancellationToken ct) => Ok(await _itemService.SearchByAliasAsync(alias, ct));
    }
}
