// Copyright (c) 2023 DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DEMAConsulting.VHDLTest.Utilities;

namespace DEMAConsulting.VHDLTest.Cli;

/// <summary>
///     Parses the raw command-line argument array and aggregates all typed CLI options,
///     output channels, and runtime state for the lifetime of a single VHDLTest invocation.
/// </summary>
/// <remarks>
///     Context is the single point of truth for all command-line–derived state. It aggregates
///     parsed flags and path options, owns the optional log-file <see cref="StreamWriter"/>,
///     and exposes unified output methods so callers do not need to manage multiple output
///     targets. Implements <see cref="IDisposable"/> to ensure the log-file writer is closed
///     deterministically; always construct via <see cref="Create"/> and wrap in a
///     <c>using</c> statement.
///     <para>
///         This class is not thread-safe. <see cref="Errors"/> is a mutable field with no
///         synchronization; external locking is required when accessing from multiple threads.
///     </para>
/// </remarks>
public sealed class Context : IDisposable
{
    /// <summary>
    ///     Every option name the command line accepts.
    /// </summary>
    /// <remarks>
    ///     An option that takes a value must not swallow another option of the tool as that value (for
    ///     example <c>--log --silent</c>), so the next token is checked against this exact list. Other
    ///     values that start with <c>-</c> are still accepted.
    /// </remarks>
    private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
    {
        "-v", "--version",
        "-h", "-?", "--help",
        "--silent",
        "--verbose",
        "-0", "--exit-0",
        "--validate",
        "--depth",
        "-l", "--log",
        "-c", "--config",
        "-r", "--result", "--results",
        "-s", "--simulator",
        "--"
    };

    /// <summary>
    ///     Output log-file writer (when logging output to file)
    /// </summary>
    private StreamWriter? _log;

    /// <summary>
    ///     Initializes a new instance of the Context class.
    /// </summary>
    /// <remarks>
    ///     Private to enforce construction via the <see cref="Create"/> factory method.
    ///     Ownership of <paramref name="log"/> is transferred to this instance; the writer
    ///     will be disposed when this instance is disposed via <see cref="Dispose"/>.
    /// </remarks>
    /// <param name="log">Optional log-file writer; may be null when logging is not configured.</param>
    private Context(StreamWriter? log)
    {
        _log = log;
    }

    /// <summary>
    ///     Gets a value indicating whether the version has been requested via <c>-v</c> or <c>--version</c>.
    /// </summary>
    public bool Version { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether help has been requested via <c>-h</c>, <c>-?</c>, or <c>--help</c>.
    /// </summary>
    public bool Help { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether silent-output has been requested via <c>--silent</c>.
    /// </summary>
    public bool Silent { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether verbose output should be written, set via <c>--verbose</c>.
    /// </summary>
    public bool Verbose { get; private init; }

    /// <summary>
    ///     Gets a flag indicating whether to force a zero exit-code on test failures, set via <c>-0</c> or <c>--exit-0</c>.
    /// </summary>
    public bool ExitZero { get; private init; }

    /// <summary>
    ///     Gets a flag indicating whether to perform validation, set via <c>--validate</c>.
    /// </summary>
    public bool Validate { get; private init; }

    /// <summary>
    ///     Gets the depth of the validation report.
    /// </summary>
    /// <value>
    ///     Number of heading levels to include in the validation report output. Defaults to
    ///     <c>1</c> when <c>--depth</c> is not specified. Must be greater than or equal to
    ///     <c>1</c>; passing a value less than <c>1</c> causes <see cref="Create"/> to throw
    ///     <see cref="InvalidOperationException"/>.
    /// </value>
    public int Depth { get; private init; }

    /// <summary>
    ///     Gets the path to the YAML configuration file for the test run, set via <c>-c</c> or <c>--config</c>.
    /// </summary>
    /// <value>The configuration file path, or <see langword="null"/> when the flag was absent from the command line.</value>
    public string? ConfigFile { get; private init; }

    /// <summary>
    ///     Gets the path where test results will be saved, set via <c>-r</c>, <c>--result</c>, or <c>--results</c>.
    /// </summary>
    /// <value>The results file path, or <see langword="null"/> when the flag was absent from the command line.</value>
    public string? ResultsFile { get; private init; }

    /// <summary>
    ///     Gets the name of the simulator to use for the test run, set via <c>-s</c> or <c>--simulator</c>.
    /// </summary>
    /// <value>The simulator name, or <see langword="null"/> when the flag was absent from the command line.</value>
    public string? Simulator { get; private init; }

    /// <summary>
    ///     Gets the optional list of test names to run; when set, only matching tests are executed.
    ///     Populated from positional arguments or tokens after <c>--</c> on the command line.
    /// </summary>
    /// <value>A read-only list of test names, or <see langword="null"/> when no positional arguments were provided.</value>
    public IReadOnlyList<string>? CustomTests { get; private init; }

    /// <summary>
    ///     Gets the number of errors encountered during the test run.
    /// </summary>
    public int Errors { get; private set; }

    /// <summary>
    ///     Gets the process exit code to return on completion.
    /// </summary>
    /// <value>Returns <c>0</c> when <see cref="Errors"/> is zero; returns <c>1</c> when <see cref="Errors"/> is greater than zero.</value>
    public int ExitCode => Errors > 0 ? 1 : 0;

    /// <summary>
    ///     Flushes and closes the log-file writer, releasing all resources held by this instance.
    /// </summary>
    public void Dispose()
    {
        _log?.Dispose();
        _log = null;
    }

    /// <summary>
    ///     Writes colored text without a line terminator to the console (unless silent mode is
    ///     active) and to the log file.
    /// </summary>
    /// <remarks>
    ///     The log-file write is unconditional with respect to the Silent flag; only the console
    ///     write is suppressed.
    /// </remarks>
    /// <param name="color">Text color</param>
    /// <param name="text">Text to write</param>
    public void Write(ConsoleColor color, string text)
    {
        // Write to the console if not silent
        if (!Silent)
        {
            Console.ForegroundColor = color;
            try
            {
                Console.Write(text);
            }
            finally
            {
                Console.ResetColor();
            }
        }

        // Write to the optional log
        _log?.Write(text);
    }

    /// <summary>
    ///     Writes a line of text to all configured outputs only when verbose mode is active.
    /// </summary>
    /// <remarks>
    ///     If <see cref="Verbose"/> is false the call is a no-op. When Verbose is true the line
    ///     is written to the console (unless <see cref="Silent"/> is true) and to the log file.
    /// </remarks>
    /// <param name="text">Text to write</param>
    public void WriteVerboseLine(string text)
    {
        // Skip if not verbose
        if (!Verbose)
        {
            return;
        }

        // Write to the console unless silent
        if (!Silent)
        {
            Console.WriteLine(text);
        }

        // Write to the log if specified
        _log?.WriteLine(text);
    }

    /// <summary>
    ///     Writes a line of text to all configured outputs unless silent mode is active.
    /// </summary>
    /// <remarks>
    ///     Always writes to the log file when one is open, regardless of the Silent flag.
    ///     Console output is suppressed when <see cref="Silent"/> is true.
    /// </remarks>
    /// <param name="text">Text to write</param>
    public void WriteLine(string text)
    {
        // Write to the console unless silent
        if (!Silent)
        {
            Console.WriteLine(text);
        }

        // Write to the log if specified
        _log?.WriteLine(text);
    }

    /// <summary>
    ///     Increments the error counter and writes an error message to the console (unless
    ///     silent mode is active) and unconditionally to all configured log outputs.
    /// </summary>
    /// <remarks>
    ///     <see cref="Errors"/> is always incremented, even when <paramref name="message"/> is
    ///     null. Console output is suppressed when <see cref="Silent"/> is true; log-file output
    ///     is unconditional and is always written when a log file is configured. The message,
    ///     when non-null, is written to the console in <see cref="ConsoleColor.Red"/> (unless
    ///     silent mode is active) and to the log file.
    /// </remarks>
    /// <param name="message">Error message to write</param>
    public void WriteError(string? message)
    {
        // Increment the number of errors
        Errors++;

        // Skip writing if no message provided
        if (message == null)
        {
            return;
        }

        // Write to the console unless silent
        if (!Silent)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            try
            {
                Console.WriteLine(message);
            }
            finally
            {
                Console.ResetColor();
            }
        }

        // Write to the log if specified
        _log?.WriteLine(message);
    }

    /// <summary>
    ///     Creates a new <see cref="Context"/> by parsing the supplied argument array.
    /// </summary>
    /// <remarks>
    ///     This static factory is the only supported construction path for <see cref="Context"/>.
    ///     The caller is responsible for disposing the returned instance (e.g., with a
    ///     <c>using</c> statement) to ensure any open log-file writer is flushed and closed
    ///     deterministically. Arguments are parsed left-to-right; unrecognized flags (any token
    ///     starting with <c>-</c> that does not match a known option) cause an
    ///     <see cref="InvalidOperationException"/> to be thrown. Bare tokens (tokens not starting
    ///     with <c>-</c>) are accumulated as custom test names. The separator <c>--</c> switches
    ///     all subsequent tokens to custom test names regardless of their prefix.
    /// </remarks>
    /// <param name="args">
    ///     The command-line argument array to parse. Must not be null; pass an empty array to
    ///     obtain a default-valued <see cref="Context"/>.
    /// </param>
    /// <returns>A fully initialized <see cref="Context"/> ready for use.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="args"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when an unrecognized argument flag is provided, a required option value
    ///     is missing (e.g., <c>-c</c> with no following filename) or is another option name
    ///     (e.g., <c>--log --silent</c>), or the log file cannot be opened.
    /// </exception>
    public static Context Create(string[] args)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(args);

        // Process the arguments
        var help = false;
        var version = false;
        var silent = false;
        var verbose = false;
        var exitZero = false;
        var validate = false;
        var depth = 1;
        string? logFile = null;
        string? configFile = null;
        string? resultsFile = null;
        string? simulator = null;
        var customTests = new List<string>();
        var e = args.AsEnumerable().GetEnumerator();
        while (e.MoveNext())
        {
            var arg = e.Current;
            switch (arg)
            {
                case "-v":
                case "--version":
                    // Save version query
                    version = true;
                    break;

                case "-h":
                case "-?":
                case "--help":
                    // Save help query
                    help = true;
                    break;

                case "--silent":
                    // Handle silent flag
                    silent = true;
                    break;

                case "--verbose":
                    // Handle verbose flag
                    verbose = true;
                    break;

                case "-0":
                case "--exit-0":
                    // Handle exit-zero flag
                    exitZero = true;
                    break;

                case "--validate":
                    // Handle validate flag
                    validate = true;
                    break;

                case "--depth":
                    // Handle validation markdown depth
                    var depthArgument = GetArgument(e, "Missing depth argument");
                    if (!int.TryParse(depthArgument, out depth) || depth < 1)
                    {
                        throw new InvalidOperationException($"Invalid value '{depthArgument}' for option '--depth'; expected an integer greater than or equal to 1.");
                    }

                    break;

                case "-l":
                case "--log":
                    // Handle logging output
                    logFile = GetArgument(e, "Missing log output file name");
                    break;

                case "-c":
                case "--config":
                    // Handle configuration file
                    configFile = GetArgument(e, "Missing configuration file name");
                    break;

                case "-r":
                case "--result":
                case "--results":
                    // Handle results file
                    resultsFile = GetArgument(e, "Missing results file name");
                    break;

                case "-s":
                case "--simulator":
                    // Handle simulator name
                    simulator = GetArgument(e, "Missing simulator name");
                    break;

                case "--":
                    // Handle custom tests
                    while (e.MoveNext())
                    {
                        customTests.Add(e.Current);
                    }

                    break;

                default:
                    if (arg.StartsWith('-'))
                    {
                        throw new InvalidOperationException($"Unsupported option {arg}");
                    }

                    // Handle custom tests
                    customTests.Add(arg);
                    break;
            }
        }

        return new Context(logFile != null ? OpenLogFile(logFile) : null)
        {
            Version = version,
            Help = help,
            Silent = silent,
            Verbose = verbose,
            ExitZero = exitZero,
            Validate = validate,
            Depth = depth,
            ConfigFile = configFile,
            ResultsFile = resultsFile,
            Simulator = simulator,
            CustomTests = customTests.Count > 0 ? customTests.AsReadOnly() : null
        };
    }

    /// <summary>
    ///     Opens the log file for writing, creating its folder when that folder does not exist.
    /// </summary>
    /// <param name="logFile">Path of the log file. Must not be null.</param>
    /// <returns>The log-file writer; ownership passes to the caller.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the folder cannot be created or the file cannot be opened (a file-system error
    ///     or a malformed path).
    /// </exception>
    private static StreamWriter OpenLogFile(string logFile)
    {
        try
        {
            // Create the folder of the log file when it does not exist, then open the file
            PathHelpers.CreateParentDirectory(logFile);
            return new StreamWriter(logFile);
        }
        catch (Exception ex) when (PathHelpers.IsFileWriteError(ex))
        {
            throw new InvalidOperationException($"Failed to open log file '{logFile}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Advances the enumerator to the next argument and returns it, centralizing the
    ///     enumerator-exhaustion check across all value-argument call sites in
    ///     <see cref="Create"/> so each call site stays readable. Throws
    ///     <see cref="InvalidOperationException"/> with the caller-provided diagnostic message
    ///     when the argument array has been exhausted before the required value was found, or when
    ///     the next argument is one of the tool's own option names (so <c>--log --silent</c> does not
    ///     create a file named <c>--silent</c>).
    /// </summary>
    /// <param name="enumerator">Argument enumerator</param>
    /// <param name="message">Error message if missing</param>
    /// <returns>Next argument</returns>
    /// <exception cref="InvalidOperationException">Thrown if missing or if the next argument is an option name</exception>
    private static string GetArgument(IEnumerator<string> enumerator, string message)
    {
        if (!enumerator.MoveNext() || KnownOptions.Contains(enumerator.Current))
        {
            throw new InvalidOperationException(message);
        }

        return enumerator.Current;
    }
}
