using ApiServices;
using FileStorage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Resources;

namespace Controllers;
[Authorize]
[ApiController, Route("api/files")]
public sealed class FilesController(FileUploadStore store, IStringLocalizer<ResourceX> localizer) : ControllerBase
{
    [HttpPost, RequestSizeLimit(FileUploadStore.MaxBytes + 65536)]
    public async Task<ActionResult<UploadedFile>> Upload(IFormFile file, CancellationToken token)
    {
        if (file.Length is <= 0 or > FileUploadStore.MaxBytes)
            return BadRequest(new ApiResult(localizer["FileSizeInvalid"].Value));
        try
        {
            await using var stream = file.OpenReadStream();
            return Ok(await store.SaveAsync(stream, file.FileName, token));
        }
        catch (InvalidOperationException)
        {
            return BadRequest(new ApiResult(localizer["FileUploadFailed"].Value));
        }
    }

    [HttpDelete]
    public ActionResult<ApiResult> Delete(string url)
    {
        try
        {
            store.Delete(url);
            return Ok(new ApiResult(localizer["FileDeleted"].Value));
        }
        catch (InvalidOperationException)
        {
            return BadRequest(new ApiResult(localizer["FileDeleteFailed"].Value));
        }
    }
}
