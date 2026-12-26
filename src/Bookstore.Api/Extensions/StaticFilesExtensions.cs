using Bookstore.Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Bookstore.Api.Extensions;

public static class StaticFilesExtensions
{
    public static WebApplication UseBookstoreCoverStaticFiles(this WebApplication app)
    {
        var rootPath = LocalBookCoverStorage.ResolveRootPath(app.Configuration, app.Environment);
        Directory.CreateDirectory(rootPath);

        var contentTypeProvider = new FileExtensionContentTypeProvider();
        contentTypeProvider.Mappings[".jpg"] = "image/jpeg";
        contentTypeProvider.Mappings[".jpeg"] = "image/jpeg";
        contentTypeProvider.Mappings[".png"] = "image/png";
        contentTypeProvider.Mappings[".webp"] = "image/webp";

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(rootPath),
            RequestPath = LocalBookCoverStorage.UrlPrefix.TrimEnd('/'),
            ContentTypeProvider = contentTypeProvider,
            ServeUnknownFileTypes = false,
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Context.Response.Headers["Cache-Control"] = "public, max-age=86400";
            }
        });

        return app;
    }
}
