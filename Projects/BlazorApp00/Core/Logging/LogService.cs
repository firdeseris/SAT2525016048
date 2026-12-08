using Microsoft.AspNetCore.Components.Authorization;
 
namespace Logging;
 
public sealed class LogService(FileLogger fileLogger, DbLogger dbLogger, ILogger<LogService> logger,

    AuthenticationStateProvider authentication)

{

    public async Task WriteAsync(string operation, string message, bool isError = false, string category = "Log")

    {

        var userName = await GetUserNameAsync();

        var entry = new LogEntry

        {

            Level = isError ? "Error" : "Information",

            Operation = operation,

            Message = $"Kullanıcı: {userName} | {message}",

            Category = string.IsNullOrWhiteSpace(category) ? "Log" : category,

        };
 
        // Bir log hedefindeki hata diğer hedefe yazmayı ve asıl işlemi engellemez.

        try { await fileLogger.WriteAsync(entry); }

        catch (Exception ex) { logger.LogError(ex, "FileLogger yazma hatası"); }
 
        try { await dbLogger.WriteAsync(entry); }

        catch (Exception ex)

        {

            logger.LogError(ex, "DbLogger yazma hatası");

            try

            {

                await fileLogger.WriteAsync(new LogEntry

                {

                    Level = "Error",

                    Category = entry.Category,

                    Operation = "DbLogger",

                    Message = $"Kullanıcı: {userName} | {ex.Message}"

                });

            }

            catch (Exception fileError) { logger.LogError(fileError, "FileLogger yazma hatası"); }

        }

    }
 
    private async Task<string> GetUserNameAsync()

    {

        try

        {

            var user = (await authentication.GetAuthenticationStateAsync()).User;

            if (user.Identity?.IsAuthenticated != true) return "Anonim";

            return string.IsNullOrWhiteSpace(user.Identity.Name) ? "Bilinmiyor" : user.Identity.Name;

        }

        catch (Exception ex)

        {

            logger.LogWarning(ex, "Log için kullanıcı bilgisi alınamadı");

            return "Bilinmiyor";

        }

    }

}

 