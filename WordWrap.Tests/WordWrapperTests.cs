using System;
using Xunit;

namespace WordWrap.Tests;

public class WordWrapperTests
{
    private static string[] SplitLines(string s) => s.Split('\n');

    private static void AssertAllLinesWithinWidth(string wrapped, int width)
    {
        foreach (var line in SplitLines(wrapped))
            Assert.True(line.Length <= width, $"Line '{line}' exceeds width {width}");
    }

    [Fact]
    public void Throws_On_Width_Zero_Or_Negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WordWrapper.Wrap("x", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => WordWrapper.Wrap("x", -1));
    }

    [Fact]
    public void Null_And_Empty_Return_Empty()
    {
        Assert.Equal(string.Empty, WordWrapper.Wrap(null!, 10));
        Assert.Equal(string.Empty, WordWrapper.Wrap(string.Empty, 10));
    }

    [Fact]
    public void Newline_Normalization_CRLF_CR_LF()
    {
        var w = 100;
        Assert.Equal("a\nb", WordWrapper.Wrap("a\r\nb", w));
        Assert.Equal("a\nb", WordWrapper.Wrap("a\rb", w));
        Assert.Equal("a\nb", WordWrapper.Wrap("a\nb", w));
    }

    [Fact]
    public void Consecutive_Blank_Lines_Are_Preserved()
    {
        var w = 100;
        Assert.Equal("a\n\nb", WordWrapper.Wrap("a\n\nb", w));
        Assert.Equal("\n\n", WordWrapper.Wrap("\r\n\r\n", w));
    }

    [Fact]
    public void Wraps_By_Whitespace_With_Trimming_And_Skipping()
    {
        var input = "one  two\t   three";
        var wrapped = WordWrapper.Wrap(input, 6);
        Assert.Equal("one\ntwo\nthree", wrapped);
        AssertAllLinesWithinWidth(wrapped, 6);
    }

    [Fact]
    public void Long_Word_Splits_Without_Hyphenation()
    {
        var wrapped = WordWrapper.Wrap("abcdefghij", 4);
        Assert.Equal("abcd\nefgh\nij", wrapped);
        AssertAllLinesWithinWidth(wrapped, 4);
    }

    [Fact]
    public void Width_One_Emits_One_Char_Per_Line()
    {
        var wrapped = WordWrapper.Wrap("abc", 1);
        Assert.Equal("a\nb\nc", wrapped);
        AssertAllLinesWithinWidth(wrapped, 1);
    }

    [Fact]
    public void Leading_Whitespace_Skipped_Trailing_Trimmed()
    {
        var wrapped = WordWrapper.Wrap("  one two  ", 5);
        Assert.Equal("one\ntwo", wrapped);
        AssertAllLinesWithinWidth(wrapped, 5);
    }

    [Fact]
    public void Boundary_At_Window_With_Whitespace()
    {
        var wrapped = WordWrapper.Wrap("one two", 4); // space at index 3 -> break at space
        Assert.Equal("one\ntwo", wrapped);
    }

    [Fact]
    public void No_Whitespace_In_Window_Split_At_Width_Then_Skip()
    {
        var wrapped = WordWrapper.Wrap("abcd e", 4); // no whitespace in first 4, then space
        Assert.Equal("abcd\ne", wrapped);
    }

    [Fact]
    public void Unicode_Whitespace_Acts_As_Break()
    {
        // EM SPACE U+2003 is whitespace per char.IsWhiteSpace
        var input = "a\u2003b";
        var wrapped = WordWrapper.Wrap(input, 2);
        Assert.Equal("a\nb", wrapped);
    }

    [Fact]
    public void Idempotent_For_Same_Width()
    {
        var text = "Lorem ipsum dolor sit amet";
        var w = 7;
        var once = WordWrapper.Wrap(text, w);
        var twice = WordWrapper.Wrap(once, w);
        Assert.Equal(once, twice);
    }

    [Theory]
    [InlineData("", 10)]
    [InlineData("a", 1)]
    [InlineData("a b c d e f g", 3)]
    [InlineData("withsomelonglonglongword", 5)]
    [InlineData("line1\r\nline2\nline3\rline4", 8)]
    public void Invariant_No_Line_Exceeds_Width(string text, int width)
    {
        var wrapped = WordWrapper.Wrap(text, width);
        AssertAllLinesWithinWidth(wrapped, width);
    }

    [Fact]
    public void Preserves_Empty_Physical_Line()
    {
        var wrapped = WordWrapper.Wrap("a\n\nb", 10);
        Assert.Equal("a\n\nb", wrapped);
    }

    [Fact]
    public void Break_Exactly_At_Boundary_When_Char_At_Width_Is_Whitespace()
    {
        var wrapped = WordWrapper.Wrap("abcd ef", 5); // window [0..5) -> index 4 is space
        Assert.Equal("abcd\nef", wrapped);
    }
}
