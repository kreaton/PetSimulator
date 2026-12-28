using Xunit;
using PetSimulator.Core;

namespace PetSimulator.Tests;

public sealed class BasicTests : IDisposable
{
    readonly string _folder = Path.Combine(Path.GetTempPath(), "pet-tests-" + Guid.NewGuid().ToString("N"));
    readonly BasicMachine _pet;

    public BasicTests()
    {
        _pet = new(new TapeFolder(_folder));
        _pet.Keyboard.NonInteractive = true;
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    static string P(string text) => Petscii.Decode(text, false);

    /// <summary>Clears the screen, enters the lines, and returns the screen without READY.</summary>
    string Do(params string[] lines)
    {
        _pet.Screen.Clear();
        foreach (var l in lines) _pet.Enter(P(l));
        return string.Join("\n", _pet.Screen.GetText().Split('\n').Where(s => s is not ("" or "READY." or "ready.")));
    }

    string Run(string program)
    {
        _pet.LoadFromWindow(program, null);
        return Do("RUN");
    }

    [Fact]
    public void Banner()
    {
        Assert.Equal("### COMMODORE BASIC ###\n\n 31743 BYTES FREE\n\nREADY.", _pet.Screen.GetText());
    }

    [Theory]
    [InlineData("1+2*3", " 7")]
    [InlineData("-2^2", "-4")]
    [InlineData("2^-1", " .5")]
    [InlineData("2^3^2", " 64")]
    [InlineData("(1+2)*3", " 9")]
    [InlineData("10/4", " 2.5")]
    [InlineData("1/3", " .333333333")]
    [InlineData(".01", " .01")]
    [InlineData(".001", " 1E-03")]
    [InlineData("1E9", " 1E+09")]
    [InlineData("999999999", " 999999999")]
    [InlineData("123456789012", " 1.23456789E+11")]
    [InlineData("1.5E-10", " 1.5E-10")]
    [InlineData("π", " 3.14159265")]
    [InlineData("3=3", "-1")]
    [InlineData("3<>3", " 0")]
    [InlineData("3>=3", "-1")]
    [InlineData("NOT 0", "-1")]
    [InlineData("NOT 1=2", "-1")]
    [InlineData("5 AND 3", " 1")]
    [InlineData("5 OR 3", " 7")]
    [InlineData("INT(-1.5)", "-2")]
    [InlineData("ABS(-3)", " 3")]
    [InlineData("SGN(-3)", "-1")]
    [InlineData("SQR(16)", " 4")]
    [InlineData("LEN(\"HELLO\")", " 5")]
    [InlineData("ASC(\"A\")", " 65")]
    [InlineData("VAL(\"12.5X\")", " 12.5")]
    [InlineData("VAL(\"-1E2\")", "-100")]
    [InlineData("LEFT$(\"HELLO\",2)+MID$(\"HELLO\",3,1)+RIGHT$(\"HELLO\",2)", "HELLO")]
    [InlineData("MID$(\"HELLO\",4)", "LO")]
    [InlineData("CHR$(65)", "A")]
    [InlineData("STR$(5)+\"X\"", " 5X")]
    [InlineData("\"A\"<\"B\"", "-1")]
    [InlineData("ATN(1)*4", " 3.14159265")]
    [InlineData("SIN(0)", " 0")]
    [InlineData("EXP(1)", " 2.71828183")]
    [InlineData("PEEK(50000)", " 1")]
    [InlineData("FRE(0)", " 31743")]
    public void Expressions(string e, string expected) => Assert.Equal(expected, Do("PRINT " + e));

    [Theory]
    [InlineData("PRINT 1/0", "?DIVISION BY ZERO ERROR")]
    [InlineData("PRNT", "?SYNTAX ERROR")]
    [InlineData("PRINT \"A\"+1", "?TYPE MISMATCH ERROR")]
    [InlineData("A=\"X\"", "?TYPE MISMATCH ERROR")]
    [InlineData("A%=40000", "?ILLEGAL QUANTITY ERROR")]
    [InlineData("PRINT 1E38*10", "?OVERFLOW ERROR")]
    [InlineData("PRINT A(11)", "?BAD SUBSCRIPT ERROR")]
    [InlineData("DIM A(5):DIM A(5)", "?REDIM'D ARRAY ERROR")]
    [InlineData("DIM A(200,200)", "?OUT OF MEMORY ERROR")]
    [InlineData("GOTO 50", "?UNDEF'D STATEMENT ERROR")]
    [InlineData("NEXT", "?NEXT WITHOUT FOR ERROR")]
    [InlineData("RETURN", "?RETURN WITHOUT GOSUB ERROR")]
    [InlineData("PRINT FNA(1)", "?UNDEF'D FUNCTION ERROR")]
    [InlineData("READ A", "?OUT OF DATA ERROR")]
    [InlineData("INPUT A", "?ILLEGAL DIRECT ERROR")]
    [InlineData("CONT", "?CAN'T CONTINUE ERROR")]
    [InlineData("LOAD\"NOTHERE\"", "SEARCHING FOR NOTHERE\n?FILE NOT FOUND ERROR")]
    [InlineData("SYS 1024", "?NO MACHINE CODE ERROR")]
    [InlineData("SCORE=1", "?SYNTAX ERROR")]        // contains OR, as on the real machine
    [InlineData("PRINT ASC(\"\")", "?ILLEGAL QUANTITY ERROR")]
    [InlineData("PRINT (1", "?SYNTAX ERROR")]
    public void Errors(string line, string expected) => Assert.Equal(expected, Do(line));

    [Fact]
    public void ErrorNamesLine() => Assert.Equal("?DIVISION BY ZERO ERROR IN 20", Run("10 A=0\n20 PRINT 1/A"));

    [Fact]
    public void Loops()
    {
        Assert.Equal(" 1  2  3", Run("10 FOR I=1 TO 3:PRINT I;:NEXT"));
        Assert.Equal(" 3  1 -1", Run("10 FOR I=3 TO -1 STEP -2:PRINT I;:NEXT I"));
        Assert.Equal(" 5", Run("10 FOR I=5 TO 1:PRINT I;:NEXT I"));
        Assert.Equal(" 11  12  21  22", Run("10 FOR I=1 TO 2:FOR J=1 TO 2:PRINT I*10+J;:NEXT J,I"));
        Assert.Equal(" 0  .1  .2  .3", Run("10 FOR I=0 TO .3 STEP .1:PRINT I;:NEXT"));
        Assert.Equal(" 1  2", Do("FOR I=1 TO 2:PRINT I;:NEXT"));
    }

    [Fact]
    public void JumpsAndSubroutines()
    {
        Assert.Equal("SUB\nBACK", Run("10 GOSUB 100:PRINT \"BACK\"\n20 END\n100 PRINT \"SUB\":RETURN"));
        Assert.Equal("B\nDONE", Run("10 ON 2 GOSUB 100,200:PRINT \"DONE\":END\n100 PRINT \"A\":RETURN\n200 PRINT \"B\":RETURN"));
        Assert.Equal("NONE", Run("10 ON 3 GOTO 100,200\n20 PRINT \"NONE\":END\n100 STOP\n200 STOP"));
        Assert.Equal("YES", Run("10 IF 1 THEN 30\n20 PRINT \"NO\"\n30 PRINT \"YES\""));
        Assert.Equal("NEXT LINE", Run("10 IF 0 THEN PRINT \"NO\":PRINT \"NOR THIS\"\n20 PRINT \"NEXT LINE\""));
        Assert.Equal("OK", Run("10 GO TO 30\n20 STOP\n30 PRINT \"OK\""));
        Assert.Equal("?OUT OF MEMORY ERROR IN 10", Run("10 GOSUB 10"));
    }

    [Fact]
    public void DataStatements()
    {
        Assert.Equal(" 1 -2 HELLO, YOU:X", Run("10 READ A,B,C$,D$:PRINT A;B;C$;D$\n20 DATA 1,-2,\"HELLO, YOU:\"\n30 REM DATA 9\n40 DATA X"));
        Assert.Equal(" 7  7", Run("10 DATA 7\n20 READ A:RESTORE:READ B:PRINT A;B"));
        Assert.Equal("?SYNTAX ERROR IN 20", Run("10 READ A\n20 DATA X"));
    }

    [Fact]
    public void FunctionsAndNames()
    {
        Assert.Equal(" 9  2", Run("10 X=2:DEF FNS(X)=X*X\n20 PRINT FNS(3);X"));
        Assert.Equal(" 5", Do("COUNT=5:PRINT CO"));
        Assert.Equal(" 1  2 S", Do("A=1:A%=2.9:A$=\"S\":PRINT A;A%;A$"));
        Assert.Equal("?OUT OF MEMORY ERROR IN 20", Run("10 DEF FNA(X)=FNA(X)\n20 PRINT FNA(1)"));
    }

    [Fact]
    public void PrintZones()
    {
        Assert.Equal("A         B         C", Do("PRINT \"A\",\"B\",\"C\""));
        Assert.Equal("     X  Y", Do("PRINT TAB(5);\"X\";SPC(2);\"Y\""));
    }

    [Fact]
    public void InputAsksAgain()
    {
        _pet.LoadFromWindow("10 INPUT \"AGE\";A\n20 INPUT B,C$\n30 PRINT A;B;C$", null);
        _pet.Keyboard.Type(P("X\r42\r7\rYES,NO\r"));
        Assert.Equal("AGE? X\n?REDO FROM START\n? 42\n? 7\n?? YES,NO\n?EXTRA IGNORED\n 42  7 YES", Do("RUN"));
    }

    [Fact]
    public void EmptyInputStopsAndContRepeats()
    {
        _pet.LoadFromWindow("10 INPUT A\n20 PRINT A", null);
        _pet.Keyboard.Type("\r");
        Assert.Equal("?", Do("RUN"));
        _pet.Keyboard.Type("5\r");
        Assert.Equal("? 5\n 5", Do("CONT"));
    }

    [Fact]
    public void GetReadsKeys()
    {
        _pet.LoadFromWindow("10 GET A$:IF A$=\"\" THEN 10\n20 PRINT A$", null);
        _pet.Keyboard.Type("K");
        Assert.Equal("K", Do("RUN"));
    }

    [Fact]
    public void StopAndCont()
    {
        Assert.Equal("BREAK IN 20", Run("10 A=5\n20 STOP\n30 PRINT A"));
        Assert.Equal(" 6", Do("A=6", "CONT"));
    }

    [Fact]
    public void StopKeyBreaksLoop()
    {
        _pet.LoadFromWindow("10 GOTO 10", null);
        var timer = new Timer(_ => _pet.Keyboard.Stop(), null, 100, -1);
        Assert.Equal("BREAK IN 10", Do("RUN"));
        timer.Dispose();
    }

    [Fact]
    public void EditingProgram()
    {
        Do("20 PRINT \"B\"", "10 PRINT\"A\"", "30 ?\"C\"", "20", "5 pO59468,14");
        Assert.Equal("5 PO59468,14\n10 PRINT\"A\"\n30 PRINT\"C\"", Do("LIST"));   // lower-case p is a plain P here: no abbreviation
        Assert.Equal("10 PRINT\"A\"", Do("LIST 10"));
        Assert.Equal("10 PRINT\"A\"\n30 PRINT\"C\"", Do("LIST 10-"));
        Assert.Equal("", Do("NEW", "LIST"));
    }

    [Fact]
    public void Abbreviations()
    {
        // P shift-O, L shift-I
        _pet.Screen.Clear();
        _pet.Enter("10 P\u00CF1024,1");
        _pet.Enter("L\u00C9");
        Assert.Contains("10 POKE1024,1", _pet.Screen.GetText());
    }

    [Fact]
    public void PokeReachesScreen()
    {
        _pet.Enter(P("PRINT CHR$(147)"));
        _pet.Enter("POKE 33767,83");
        Assert.Equal(83, _pet.Memory[33767]);
        Assert.EndsWith("♥", _pet.Screen.GetText());
        Assert.Contains(" 83", Do("PRINT PEEK(33767);", "POKE 33767,83:PRINT PEEK(33767)"));
    }

    [Fact]
    public void RandomIsRepeatable()
    {
        Assert.Equal("-1", Do("A=RND(-5):B=RND(1):C=RND(-5):PRINT B=RND(1)"));
        Assert.Equal(" 0", Run("10 F=0:FOR I=1 TO 2000:R=RND(1):IF R<0 OR R>=1 THEN F=1\n20 S=S+R:NEXT:IF S<900 OR S>1100 THEN F=2\n30 PRINT F"));
    }

    [Fact]
    public void Clock() => Assert.Equal("123456", Do("TI$=\"123456\":PRINT TI$"));

    // ----- The screen editor -----

    void TypeAtPrompt(string keys)
    {
        _pet.Keyboard.Type(P(keys));
        // Run ends with InvalidOperationException when the typed keys are used up
        Assert.Throws<InvalidOperationException>(() => _pet.Run(CancellationToken.None));
    }

    [Fact]
    public void ScreenEditorChangesListedLine()
    {
        TypeAtPrompt("10 PRINT \"CAT\"\r{CLR}LIST\r{UP 2}{RIGHT 10}DOG\r{CLR}LIST\r");
        Assert.Contains("10 PRINT \"DOG\"", _pet.Screen.GetText());
    }

    [Fact]
    public void QuoteModeKeepsControlCodes()
    {
        TypeAtPrompt("10 PRINT \"{CLR}{DOWN}X\"\r");
        Assert.Equal("10 PRINT \"{CLR}{DOWN}X\"\n", _pet.GetProgramText());
    }

    [Fact]
    public void LongLinesSpanTwoRows()
    {
        string line = "10 PRINT \"" + new string('X', 60) + "\"";
        TypeAtPrompt(line + "\r");
        Assert.Equal(line + "\n", _pet.GetProgramText());
        // Growing a listed line over the edge must not swallow the line below it
        TypeAtPrompt("NEW\r{CLR}10 REM " + new string('A', 30) + "\r20 REM B\r{HOME}{RIGHT 37}CCCCCC\r");
        Assert.Equal("10 REM " + new string('A', 30) + "CCCCCC\n20 REM B\n", _pet.GetProgramText());
    }

    [Fact]
    public void InsertAndDelete()
    {
        TypeAtPrompt("10 REM ACD{LEFT 2}{INST}B\r");
        Assert.Equal("10 REM ABCD\n", _pet.GetProgramText());
        TypeAtPrompt("10 REM ABX{DEL}C\r");
        Assert.Equal("10 REM ABC\n", _pet.GetProgramText());
    }

    [Fact]
    public void PrintingScrolls()
    {
        Run("10 FOR I=1 TO 30:PRINT I:NEXT");
        Assert.StartsWith(" 9\n 10", _pet.Screen.GetText().TrimStart('\n'));
    }

    // ----- Text files -----

    [Fact]
    public void EveryCharacterSurvivesTextFile()
    {
        foreach (bool lower in new[] { false, true })
        {
            var all = Enumerable.Range(1, 255).Where(c => c is not (13 or 34)).Select(c => (char)c).Chunk(60)
                .Select((c, i) => new ProgramLine(i + 1, Tok.Tokenize("PRINT \"" + new string(c) + "\":REM " + new string(c)))).ToArray();
            var (back, isLower) = ProgramText.Load(ProgramText.Save(all, lower));
            Assert.Equal(lower, isLower);
            Assert.Equal(all.Length, back.Length);
            for (int i = 0; i < all.Length; i++) Assert.Equal(all[i].Code, back[i].Code);
        }
    }

    [Fact]
    public void SaveLoadVerify()
    {
        string program = "10 PRINT \"{CLR}♥ HI\":A=π\n20 DATA A,\"B\":REM ♠ X\n30 IF A>=3 THEN PRINT A*2^2\n";
        _pet.LoadFromWindow(program, null);
        Assert.True(_pet.Dirty);
        Assert.Equal("WRITING TEST", Do("SAVE\"TEST\""));
        Assert.False(_pet.Dirty);
        Assert.Equal(program, File.ReadAllText(Path.Combine(_folder, "TEST.bas")));
        Assert.EndsWith("OK", Do("VERIFY\"TEST\""));
        Assert.EndsWith("?VERIFY ERROR", Do("20", "VERIFY\"TEST\""));
        Assert.EndsWith("LOADING", Do("NEW", "LOAD\"TE*\",8"));
        Assert.Equal(program, _pet.GetProgramText());
        Do("SAVE\"TEST\"");
        Assert.True(File.Exists(Path.Combine(_folder, "TEST.bas.bak")));
        Assert.Contains("10 LOAD\"TEST\"", Do("LOAD\"$\",8", "LIST"));
    }

    [Fact]
    public void ProgramCanLoadTheNext()
    {
        _pet.LoadFromWindow("10 PRINT \"SECOND\";A", null);
        Do("SAVE\"TWO\"");
        Assert.EndsWith("SECOND 7", Run("10 A=7\n20 LOAD\"TWO\""));
    }

    [Theory]
    [InlineData("..\\..\\EVIL")]
    [InlineData("../EVIL")]
    [InlineData("C:EVIL")]
    [InlineData("CON")]
    public void NamesStayInFolder(string name)
    {
        string path = new TapeFolder(_folder).PathFor(name, ".bas");
        Assert.Equal(Path.GetFullPath(_folder), Path.GetDirectoryName(Path.GetFullPath(path)));
        Assert.NotEqual("CON", Path.GetFileNameWithoutExtension(path));
    }

    [Fact]
    public void TextFilesAreForgiving()
    {
        var (lines, _) = ProgramText.Load("\uFEFF; comment\r\n\r\n20 print \"hi\"\r\n10 for i=1 to 3\r\n");
        Assert.Equal("10 FOR I=1 TO 3\n20 PRINT \"HI\"\n", ProgramText.Save(lines, false));
        Assert.Contains("Line 2", Assert.Throws<FormatException>(() => ProgramText.Load("10 PRINT\nHELLO")).Message);
        Assert.Contains("{FOO}", Assert.Throws<FormatException>(() => ProgramText.Load("10 PRINT \"{FOO}\"")).Message);
    }

    [Fact]
    public void LowerCaseModeKeepsCase()
    {
        string text = ";charset=lower\n10 print \"Hello World\"\n";
        _pet.LoadFromWindow(text, null);
        Assert.Equal(text, _pet.GetProgramText());
        Assert.Equal("Hello World", Do("RUN"));
        var (lines, _) = ProgramText.Load(";charset=lower\n10 PRINT \"Hi\"\n");
        Assert.Equal(Tok.Print, lines[0].Code[0]);
    }

    [Fact]
    public void DataFiles()
    {
        Assert.Equal("ANN 42  64", Run("10 OPEN 1,1,1,\"D\":PRINT#1,\"ANN\":PRINT#1,42:CLOSE 1\n20 OPEN 2,1,0,\"D\":INPUT#2,N$,A:PRINT N$;A;ST:CLOSE 2"));
        Assert.Equal("ANN\n 42 \n", File.ReadAllText(Path.Combine(_folder, "D.seq")));
        Assert.Equal("?FILE NOT OPEN ERROR", Do("PRINT#5,1"));
        Assert.Equal("?NOT OUTPUT FILE ERROR", Do("CLOSE 2:OPEN 2,8,2,\"D,S,R\":PRINT#2,1"));
        Do("NEW", "10 REM X", "OPEN 4,4:CMD 4:LIST", "PRINT#4:CLOSE 4");
        Assert.Contains("10 REM X", File.ReadAllText(Path.Combine(_folder, "PRINTER.txt")));
    }

    // ----- Samples -----

    static string Sample(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name + ".bas"));

    string RunSample(string name, string keys, int stopAfter = 0)
    {
        _pet.LoadFromWindow(Sample(name), null);
        _pet.Keyboard.Type(P(keys));
        using var timer = stopAfter > 0 ? new Timer(_ => _pet.Keyboard.Stop(), null, stopAfter, -1) : null;
        return Do("RUN");
    }

    [Fact]
    public void SamplePrograms()
    {
        Assert.Contains("NICE TO MEET YOU,  ANN  ♥", RunSample("hello", "ANN\r"));
        Assert.Contains("●", RunSample("sine", ""));
        Assert.Contains("BREAK IN", RunSample("maze", "", 200));
        string clock = RunSample("clock", "120000\r", 400);
        Assert.Contains("BREAK IN", clock);
        Assert.Contains("###", clock);
        string guess = RunSample("guess", string.Concat(Enumerable.Range(1, 100).Select(i => i + "\r")), 1500);
        Assert.Contains("PLAY AGAIN", guess);
        string snake = RunSample("snake", "", 1500);
        Assert.Contains("GAME OVER", snake);
        string book = RunSample("phonebook", "1ANN\r555-1234\r 3 4 2 5", 5000);
        Assert.True(File.Exists(Path.Combine(_folder, "PHONES.seq")));
        Assert.DoesNotContain("ERROR", book);
    }

    [Theory]
    [InlineData("geometry", "15\r 8", "CIRCUMFERENCE 31.4159|AREA 78.5398")]
    [InlineData("geometry", "24,3\r 8", "PERIMETER 14|AREA 12|DIAGONAL 5")]
    [InlineData("geometry", "31,1,5\r3,4,5\r 8", "THESE SIDES DO NOT MEET|PERIMETER 12|AREA 6|ANGLES 36.8699  53.1301  90")]
    [InlineData("geometry", "46\r2\r 8", "PERIMETER 12|AREA 10.3923|ANGLE IN EACH CORNER 120")]
    [InlineData("geometry", "53\r 8", "SURFACE 113.0973|VOLUME 113.0973")]
    [InlineData("geometry", "62,5\r 8", "SURFACE 87.9646|VOLUME 62.8319")]
    [InlineData("geometry", "73,4\r 8", "SURFACE 75.3982|VOLUME 37.6991")]
    [InlineData("interest", "1000\r5\r1\r10\r", "   1       50.00     1050.00|  10       77.57     1628.89|628.89|EFFECTIVE RATE  5 %|DOUBLES IN      14.2 YEARS")]
    [InlineData("interest", "1000\r12\r12\r1\r", "1126.83|EFFECTIVE RATE  12.683 %")]
    [InlineData("interest", "1000\r0\r1\r2\r", "        0.00     1000.00")]
    [InlineData("annuity", "16\r12\r10\r100\r 6", "SAVED IN THE END    16387.93|OF THIS PAID IN     12000.00")]
    [InlineData("annuity", "26\r12\r10\r16387.93\r 6", "EACH PAYMENT          100.00")]
    [InlineData("annuity", "35\r12\r30\r200000\r 6", "EACH PAYMENT         1073.64")]
    [InlineData("annuity", "30\r12\r1\r1200\r 6", "EACH PAYMENT          100.00|ALL INTEREST            0.00")]
    [InlineData("annuity", "45\r1\r10\r1000\r 6", "WORTH TODAY          7721.73")]
    [InlineData("annuity", "55\r12\r200000,1073.65\r 6", "PAYMENTS 360 OR 30 YEARS")]
    [InlineData("annuity", "55\r12\r200000,800\r 6", "NEVER PAID BACK")]
    [InlineData("loan", "1000\r12\r12\r12\r", "EACH PAYMENT       88.85|  1       10.00       78.85      921.15| 12        0.88|        0.00|ALL INTEREST       66.1")]
    [InlineData("loan", "1200\r0\r12\r12\r", "EACH PAYMENT      100.00|ALL PAYMENTS     1200.00")]
    public void CalculationSamples(string sample, string keys, string expected)
    {
        _pet.LoadFromWindow(Sample(sample), null);
        _pet.Keyboard.Type(P(keys));
        using var stop = new Timer(_ => _pet.Keyboard.Stop(), null, 3000, -1);
        // The menu clears the screen, so keep what it showed
        string text = "";
        _pet.Screen.Clearing = () => text += _pet.Screen.GetText() + "\n";
        _pet.Enter("RUN");
        text += _pet.Screen.GetText();
        Assert.All(expected.Split('|'), e => Assert.Contains(e, text));
        Assert.DoesNotContain("ERROR", text);
        Assert.DoesNotContain("BREAK", text);
    }

    [Fact]
    public void PetSpeedIsClose()
    {
        _pet.PetSpeed = true;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Run("10 FOR I=1 TO 1000:NEXT");
        Assert.InRange(watch.Elapsed.TotalSeconds, .9, 4);         // slow build machines may take longer, but never less
    }
}
