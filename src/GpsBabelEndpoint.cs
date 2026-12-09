using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace GpsBabelWebApi;

/// <summary>
/// Wraps the gpsbabel command line in an HTTP endpoint.
/// </summary>
public static class GpsBabelEndpoint
{
    private static readonly TimeSpan ConversionTimeout = TimeSpan.FromSeconds(100);

    /// <summary>
    /// Converts a file using GPSBabel.
    /// </summary>
    /// <remarks>
    /// The formats and parameters are passed to the gpsbabel command line as they are, so this service must not be
    /// exposed publicly.
    /// </remarks>
    /// <param name="file">The file to convert.</param>
    /// <param name="inputFormat">The format of the file in GPSBabel command line language, such as <c>kml</c>.</param>
    /// <param name="outputFormat">The format to convert to in GPSBabel command line language, such as <c>gpx,gpxver=1.1</c>.</param>
    /// <param name="parameters">Additional arguments placed between the input and the output arguments, such as filters.</param>
    /// <returns>The converted file.</returns>
    public static async Task<Results<FileStreamHttpResult, FileContentHttpResult>> Post(
        IFormFile file,
        [FromForm] string inputFormat,
        [FromForm] string outputFormat,
        [FromForm] string? parameters)
    {
        if (inputFormat == outputFormat && string.IsNullOrEmpty(parameters))
        {
            return TypedResults.Stream(file.OpenReadStream(), file.ContentType);
        }
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var outputContent = await Convert(memoryStream.ToArray(), inputFormat, outputFormat, parameters);
        return TypedResults.File(outputContent, "application/octet-stream");
    }

    /// <remarks>
    /// The content goes through temporary files rather than the uploaded file name, since gpsbabel does not handle
    /// non ASCII file names.
    /// </remarks>
    private static async Task<byte[]> Convert(byte[] content, string inputFormat, string outputFormat, string? parameters)
    {
        var inputFileName = Path.GetTempFileName();
        var outputFileName = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(inputFileName, content);
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "gpsbabel",
                Arguments = $"-i {inputFormat} -f \"{inputFileName}\" {parameters} -o {outputFormat} -F \"{outputFileName}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath()
            })!;
            process.WaitForExit(ConversionTimeout);
            return await File.ReadAllBytesAsync(outputFileName);
        }
        finally
        {
            File.Delete(inputFileName);
            File.Delete(outputFileName);
        }
    }
}
