using System.Net;
using System.Net.Http.Json;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class BookCoverTests
{
    [Fact]
    public async Task CoverUpload_SupportsJpegPngWebp_ReplacesOldFile_AndDeleteClearsFileAndPath()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id);

        var jpegBytes = JpegBytes();
        var jpegResponse = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "file",
            jpegBytes,
            "cover.jpg",
            "image/jpeg");
        Assert.Equal(HttpStatusCode.OK, jpegResponse.StatusCode);
        var jpegBook = await jpegResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(jpegBook);
        var jpegCoverUrl = jpegBook!.CoverUrl;
        Assert.NotNull(jpegCoverUrl);
        Assert.StartsWith("/uploads/covers/", jpegCoverUrl);
        Assert.EndsWith(".jpg", jpegCoverUrl);

        var jpegPath = CoverFilePath(admin, jpegCoverUrl!);
        Assert.True(File.Exists(jpegPath));
        Assert.Equal(jpegBytes, await File.ReadAllBytesAsync(jpegPath));

        var servedJpeg = await admin.Client.GetAsync(jpegCoverUrl);
        Assert.Equal(HttpStatusCode.OK, servedJpeg.StatusCode);
        Assert.Equal("image/jpeg", servedJpeg.Content.Headers.ContentType?.MediaType);
        Assert.Equal(jpegBytes, await servedJpeg.Content.ReadAsByteArrayAsync());
        Assert.True(servedJpeg.Headers.Contains("X-Content-Type-Options"));
        Assert.Equal("nosniff", Assert.Single(servedJpeg.Headers.GetValues("X-Content-Type-Options")));

        var pngBytes = PngBytes();
        var pngResponse = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "file",
            pngBytes,
            "cover.png",
            "image/png");
        Assert.Equal(HttpStatusCode.OK, pngResponse.StatusCode);
        var pngBook = await pngResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        var pngCoverUrl = pngBook!.CoverUrl;
        Assert.NotNull(pngCoverUrl);
        Assert.NotEqual(jpegCoverUrl, pngCoverUrl);
        Assert.EndsWith(".png", pngCoverUrl);
        Assert.False(File.Exists(jpegPath));
        var pngPath = CoverFilePath(admin, pngCoverUrl!);
        Assert.True(File.Exists(pngPath));

        var servedPng = await admin.Client.GetAsync(pngCoverUrl);
        Assert.Equal(HttpStatusCode.OK, servedPng.StatusCode);
        Assert.Equal("image/png", servedPng.Content.Headers.ContentType?.MediaType);
        Assert.Equal(pngBytes, await servedPng.Content.ReadAsByteArrayAsync());

        var webpBytes = WebpBytes();
        var webpResponse = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "file",
            webpBytes,
            "cover.webp",
            "image/webp");
        Assert.Equal(HttpStatusCode.OK, webpResponse.StatusCode);
        var webpBook = await webpResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        var webpCoverUrl = webpBook!.CoverUrl;
        Assert.NotNull(webpCoverUrl);
        Assert.NotEqual(pngCoverUrl, webpCoverUrl);
        Assert.EndsWith(".webp", webpCoverUrl);
        Assert.False(File.Exists(pngPath));
        var webpPath = CoverFilePath(admin, webpCoverUrl!);
        Assert.True(File.Exists(webpPath));

        var servedWebp = await admin.Client.GetAsync(webpCoverUrl);
        Assert.Equal(HttpStatusCode.OK, servedWebp.StatusCode);
        Assert.Equal("image/webp", servedWebp.Content.Headers.ContentType?.MediaType);
        Assert.Equal(webpBytes, await servedWebp.Content.ReadAsByteArrayAsync());

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var persisted = await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id);
            Assert.Equal(webpCoverUrl, persisted.CoverImagePath);
        }

        using var anon = admin.CreateSecondaryClient();
        var publicDetailsResponse = await anon.Client.GetAsync($"/api/v1/books/{book.Id}");
        var publicDetails = await publicDetailsResponse.Content.ReadFromJsonAsync<BookDetailsDto>();
        Assert.Equal(webpCoverUrl, publicDetails!.CoverUrl);

        var deleteResponse = await admin.DeleteAsync($"/api/v1/admin/books/{book.Id}/cover");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deletedBook = await deleteResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(deletedBook);
        Assert.Null(deletedBook!.CoverUrl);
        Assert.False(File.Exists(webpPath));

        var missingCoverResponse = await admin.Client.GetAsync(webpCoverUrl);
        Assert.Equal(HttpStatusCode.NotFound, missingCoverResponse.StatusCode);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var persisted = await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id);
            Assert.Null(persisted.CoverImagePath);
        }
    }

    [Fact]
    public async Task CoverReplaceAndDelete_IgnoreMissingOldFile()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id);

        var firstUpload = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "file",
            JpegBytes(),
            "cover.jpg",
            "image/jpeg");
        Assert.Equal(HttpStatusCode.OK, firstUpload.StatusCode);
        var firstBook = await firstUpload.Content.ReadFromJsonAsync<AdminBookDto>();
        var firstPath = CoverFilePath(admin, firstBook!.CoverUrl!);
        File.Delete(firstPath);
        Assert.False(File.Exists(firstPath));

        var replacement = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "file",
            PngBytes(),
            "cover.png",
            "image/png");
        Assert.Equal(HttpStatusCode.OK, replacement.StatusCode);
        var replacedBook = await replacement.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(replacedBook!.CoverUrl);
        Assert.NotEqual(firstBook.CoverUrl, replacedBook.CoverUrl);

        var replacementPath = CoverFilePath(admin, replacedBook.CoverUrl!);
        File.Delete(replacementPath);
        Assert.False(File.Exists(replacementPath));

        var deleteResponse = await admin.DeleteAsync($"/api/v1/admin/books/{book.Id}/cover");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deletedBook = await deleteResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.Null(deletedBook!.CoverUrl);

        var secondDelete = await admin.DeleteAsync($"/api/v1/admin/books/{book.Id}/cover");
        Assert.Equal(HttpStatusCode.OK, secondDelete.StatusCode);
    }

    [Fact]
    public async Task InvalidCoverUploads_Return400ProblemDetails_AndDoNotSaveFiles()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "تاریخ");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id);

        var coversRoot = admin.Factory.CoversPath;
        var initialFileCount = Directory.Exists(coversRoot)
            ? Directory.GetFiles(coversRoot).Length
            : 0;

        var oversized = new byte[BookCoverValidator.MaxBytes + 1];
        Array.Copy(PngBytes(), oversized, PngBytes().Length);

        var invalidUploads = new (byte[] Content, string FileName, string ContentType)[]
        {
            ("hello"u8.ToArray(), "note.txt", "text/plain"),
            ("hello"u8.ToArray(), "cover.jpg", "image/jpeg"),
            (PngBytes(), "cover.png", "image/jpeg"),
            (PngBytes(), "cover.jpg", "image/jpeg"),
            ([], "empty.png", "image/png"),
            (oversized, "huge.png", "image/png")
        };

        foreach (var upload in invalidUploads)
        {
            var response = await admin.PostMultipartFileAsync(
                $"/api/v1/admin/books/{book.Id}/cover",
                "file",
                upload.Content,
                upload.FileName,
                upload.ContentType);
            var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);
            Assert.True(payload.TryGetProperty("errors", out var errors));
            Assert.True(errors.TryGetProperty("file", out _));
        }

        var wrongField = await admin.PostMultipartFileAsync(
            $"/api/v1/admin/books/{book.Id}/cover",
            "cover",
            PngBytes(),
            "cover.png",
            "image/png");
        await AuthTestClient.AssertProblemAsync(wrongField, HttpStatusCode.BadRequest);

        var finalFileCount = Directory.Exists(coversRoot)
            ? Directory.GetFiles(coversRoot).Length
            : 0;
        Assert.Equal(initialFileCount, finalFileCount);

        var bookResponse = await admin.Client.GetAsync($"/api/v1/admin/books/{book.Id}");
        var currentBook = await bookResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.Null(currentBook!.CoverUrl);
    }

    [Fact]
    public async Task CoverUploadAuthorization_Anonymous401AndCustomer403()
    {
        using var anon = AuthTestClient.Create();
        var anonymousResponse = await anon.PostMultipartFileAsync(
            "/api/v1/admin/books/1/cover",
            "file",
            PngBytes(),
            "cover.png",
            "image/png",
            useCsrf: false);
        await AuthTestClient.AssertProblemAsync(anonymousResponse, HttpStatusCode.Unauthorized);

        using var customer = anon.CreateSecondaryClient();
        var register = await customer.RegisterAsync("Cover Customer", "cover@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var customerResponse = await customer.PostMultipartFileAsync(
            "/api/v1/admin/books/1/cover",
            "file",
            PngBytes(),
            "cover.png",
            "image/png");
        await AuthTestClient.AssertProblemAsync(customerResponse, HttpStatusCode.Forbidden);
    }

    private static string CoverFilePath(AuthTestClient admin, string coverUrl)
    {
        var fileName = coverUrl.StartsWith("/uploads/covers/", StringComparison.Ordinal)
            ? coverUrl["/uploads/covers/".Length..]
            : coverUrl;
        return Path.Combine(admin.Factory.CoversPath, fileName);
    }

    private static byte[] JpegBytes()
    {
        return [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];
    }

    private static byte[] PngBytes()
    {
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    }

    private static byte[] WebpBytes()
    {
        return
        [
            (byte)'R', (byte)'I', (byte)'F', (byte)'F',
            0x00, 0x00, 0x00, 0x00,
            (byte)'W', (byte)'E', (byte)'B', (byte)'P',
            0x56, 0x50, 0x38, 0x20
        ];
    }
}
