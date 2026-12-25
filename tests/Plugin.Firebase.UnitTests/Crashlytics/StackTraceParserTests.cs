using Plugin.Firebase.Crashlytics;

namespace Plugin.Firebase.UnitTests;

public class StackTraceParserTests
{
    [Theory]
    [InlineData("   at Demo.Service.Run(String name)", "Demo.Service", "Run(String name)")]
    [InlineData("   at Demo.Service.Run(String) + 0x68", "Demo.Service", "Run(String)")]
    [InlineData("   at Demo.Service.Run() + 0x1aF", "Demo.Service", "Run()")]
    [InlineData("   at Demo.Box`1.Run[U](T, U, Int32[]) + 0x30", "Demo.Box`1", "Run[U](T, U, Int32[])")]
    [InlineData("   at Demo.Program.<>c.<Main>b__1_2() + 0x20", "Demo.Program.<>c", "<Main>b__1_2()")]
    public void parses_frames_without_file_info(string stackTrace, string className, string methodName)
    {
        var frame = Assert.Single(Parse(stackTrace));

        AssertFrame(frame, className, methodName, "<unknown>", 0);
    }

    [Theory]
    [InlineData("   at Demo.Service.Run(String name) in /src/Demo (App)/Service.cs:line 42", "Run(String name)")]
    [InlineData("   at Demo.Service.Run(String) + 0x68 in /src/Demo (App)/Service.cs:line 42", "Run(String)")]
    public void parses_frames_with_file_info(string stackTrace, string methodName)
    {
        var frame = Assert.Single(Parse(stackTrace));

        AssertFrame(frame, "Demo.Service", methodName, "/src/Demo (App)/Service.cs", 42);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void parses_jit_async_trace_and_skips_rethrow_markers(string newLine)
    {
        var stackTrace = string.Join(
            newLine,
            "   at Demo.Service.Run(String name) in /src/Service.cs:line 6",
            "   at Demo.Service.RunAsync(String name) in /src/Service.cs:line 7",
            "--- End of stack trace from previous location ---",
            "   at Demo.Program.Main()"
        );

        Assert.Collection(
            Parse(stackTrace),
            frame => AssertFrame(frame, "Demo.Service", "Run(String name)", "/src/Service.cs", 6),
            frame => AssertFrame(frame, "Demo.Service", "RunAsync(String name)", "/src/Service.cs", 7),
            frame => AssertFrame(frame, "Demo.Program", "Main()", "<unknown>", 0)
        );
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void parses_native_aot_async_trace_and_skips_rethrow_markers(string newLine)
    {
        var stackTrace = string.Join(
            newLine,
            "   at Demo.Service.Run(String) + 0x68",
            "   at Demo.Service.<RunAsync>d__2.MoveNext() + 0x44",
            "--- End of stack trace from previous location ---",
            "   at Demo.Program.Main() + 0x34"
        );

        Assert.Collection(
            Parse(stackTrace),
            frame => AssertFrame(frame, "Demo.Service", "Run(String)", "<unknown>", 0),
            frame => AssertFrame(frame, "Demo.Service.<RunAsync>d__2", "MoveNext()", "<unknown>", 0),
            frame => AssertFrame(frame, "Demo.Program", "Main()", "<unknown>", 0)
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData(" + 0x68")]
    public void parses_inner_exception_frames_after_their_marker(string offset)
    {
        var inner = new StubException("inner", $"   at Demo.Service.Run(String){offset}");
        var outer = new StubException("outer", $"   at Demo.Program.Main(){offset}", inner);

        Assert.Collection(
            StackTraceParser.Parse(outer),
            frame => AssertFrame(frame, "Demo.Program", "Main()", "<unknown>", 0),
            AssertInnerExceptionMarker,
            frame => AssertFrame(frame, "Demo.Service", "Run(String)", "<unknown>", 0)
        );
    }

    [Fact]
    public void parses_frames_of_a_thrown_exception()
    {
        var exception = Assert.Throws<InvalidOperationException>(ThrowInvalidOperation);

        Assert.Contains(
            StackTraceParser.Parse(exception),
            frame => frame.ClassName == typeof(StackTraceParserTests).FullName && frame.MethodName == "ThrowInvalidOperation()"
        );
    }

    private static void ThrowInvalidOperation() => throw new InvalidOperationException("boom");

    private static IEnumerable<StackFrame> Parse(string stackTrace) =>
        StackTraceParser.Parse(new StubException("boom", stackTrace));

    private static void AssertInnerExceptionMarker(StackFrame frame)
    {
        Assert.StartsWith("(Inner Exception #0)", frame.ClassName);
        Assert.EndsWith(": inner", frame.MethodName);
    }

    private static void AssertFrame(StackFrame frame, string className, string methodName, string fileName, int lineNumber)
    {
        Assert.Equal(className, frame.ClassName);
        Assert.Equal(methodName, frame.MethodName);
        Assert.Equal(fileName, frame.FileName);
        Assert.Equal(lineNumber, frame.LineNumber);
    }

    private sealed class StubException(string message, string stackTrace, Exception? innerException = null)
        : Exception(message, innerException)
    {
        public override string StackTrace => stackTrace;
    }
}