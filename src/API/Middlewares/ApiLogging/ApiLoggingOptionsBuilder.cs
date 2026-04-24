namespace Herkules.Platform.API.Core.Middlewares.ApiLogging;

/// <summary>
/// A builder class for constructing and configuring instances of <see cref="ApiLoggingOptions"/>.
/// </summary>
/// <remarks>
/// This class provides methods to configure logging options for API requests,
/// such as specifying paths to be excluded from logging. Once configured,
/// the <see cref="Build"/> method returns a fully constructed and immutable instance
/// of <see cref="ApiLoggingOptions"/> ready for use in application middleware.
/// </remarks>
public class ApiLoggingOptionsBuilder
{
    private readonly ApiLoggingOptions _options = new();

    /// <summary>
    /// Configures the logging options to exclude the specified paths from being logged.
    /// </summary>
    /// <param name="excludedPaths">An array of paths to exclude from logging. These paths will not be logged by the API logging middleware.</param>
    /// <returns>An instance of <see cref="ApiLoggingOptionsBuilder"/> with the excluded paths configured.</returns>
    public ApiLoggingOptionsBuilder WithExcludePaths(string[] excludedPaths)
    {
        var paths = _options.ExcludedPaths?.ToList();
        paths?.AddRange(excludedPaths);
        _options.ExcludedPaths = paths?.ToArray();
        return this;
    }

    /// <summary>
    /// Configures the logging options to exclude a single specified path from being logged.
    /// </summary>
    /// <param name="excludePath">A path to exclude from logging. This path will not be logged by the API logging middleware.</param>
    /// <returns>An instance of <see cref="ApiLoggingOptionsBuilder"/> with the specified path excluded from logging.</returns>
    public ApiLoggingOptionsBuilder WithExcludePath(string excludePath)
    {
        return WithExcludePaths([excludePath]);
    }

    /// <summary>
    /// Configures the logging options to exclude the specified files from being logged.
    /// </summary>
    /// <param name="excludedFiles">An array of file names to exclude from logging. These files will not be logged by the API logging middleware.</param>
    /// <returns>An instance of <see cref="ApiLoggingOptionsBuilder"/> with the excluded files configured.</returns>
    /// <remarks>
    /// Supports wildcards ('*')
    /// </remarks>
    public ApiLoggingOptionsBuilder WithExcludedFiles(string[] excludedFiles)
    {
        var files = _options.ExcludedFiles?.ToList();
        files?.AddRange(excludedFiles);
        _options.ExcludedFiles = files?.ToArray();
        return this;
    }

    /// <summary>
    /// Configures the logging options to exclude the specified file from being logged.
    /// </summary>
    /// <param name="excludedFile">The name of the file to exclude from logging. This file will not be logged by the API logging middleware.</param>
    /// <returns>An instance of <see cref="ApiLoggingOptionsBuilder"/> with the excluded file configured.</returns>
    /// <remarks>
    /// Supports wildcards ('*')
    /// </remarks>
    public ApiLoggingOptionsBuilder WithExcludedFile(string excludedFile)
    {
        return WithExcludedFiles([excludedFile]);
    }

    /// <summary>
    /// Builds and returns an instance of <see cref="ApiLoggingOptions"/> with the current configuration settings.
    /// </summary>
    /// <returns>A configured instance of <see cref="ApiLoggingOptions"/> representing the specified logging options.</returns>
    public ApiLoggingOptions Build()
    {
        return _options;
    }
}