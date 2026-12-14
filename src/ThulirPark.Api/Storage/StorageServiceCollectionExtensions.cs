using Microsoft.Extensions.Options;
using ThulirPark.Api.Storage.Excel;

namespace ThulirPark.Api.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>
    /// Registers the storage backend named in "Storage:Provider". Only "Excel" exists today.
    /// To add a database later, add a case here (for example "SqlServer") that registers
    /// EF Core implementations of the same three repository interfaces.
    /// </summary>
    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Storage:Provider"] ?? "Excel";
        switch (provider)
        {
            case "Excel":
                services.Configure<ExcelStorageOptions>(config.GetSection(ExcelStorageOptions.Section));
                services.AddSingleton(sp =>
                {
                    var opts = sp.GetRequiredService<IOptions<ExcelStorageOptions>>().Value;
                    var env = sp.GetRequiredService<IWebHostEnvironment>();
                    var path = Path.IsPathRooted(opts.FilePath) ? opts.FilePath : Path.Combine(env.ContentRootPath, opts.FilePath);
                    return new ExcelWorkbook(path, Sheets.All);
                });
                services.AddSingleton<IUserRepository, ExcelUserRepository>();
                services.AddSingleton<ILoginRecordRepository, ExcelLoginRecordRepository>();
                services.AddSingleton<IScoreRepository, ExcelScoreRepository>();
                break;
            default:
                throw new InvalidOperationException($"Unknown Storage:Provider '{provider}'. Supported: Excel.");
        }
        return services;
    }
}
