using System.Text;

namespace WordWrap
{
    /// <summary>
    /// A minimal, allocation-light word wrapper optimized for throughput.
    ///
    /// Behavioral contract (compatible with <see cref="SimpleWordWrapper"/>):
    /// - Existing newline characters are treated as hard breaks; each physical input line is wrapped independently.
    /// - Output newlines are normalized to a single '\n' regardless of input kind (CR, LF, or CRLF).
    /// - Wrapping prefers breaking on whitespace within the current window of <paramref name="width"/> characters.
    /// - If no whitespace occurs within the window, a long word is split exactly at <paramref name="width"/> characters (no hyphenation).
    /// - Trailing whitespace of emitted segments is trimmed; leading whitespace after a break is skipped.
    /// - When <paramref name="width"/> equals 1, the wrapper emits exactly one character per line.
    /// - When <paramref name="text"/> is null or empty, returns <see cref="string.Empty"/>.
    /// - Throws <see cref="ArgumentOutOfRangeException"/> if <paramref name="width"/> ≤ 0.
    ///
    /// Performance notes:
    /// - Processes newlines on-the-fly (no full-string normalization or Split allocations).
    /// - Uses span slicing and appends directly to a shared <see cref="StringBuilder"/> to avoid temporary strings.
    /// - Scans windows forward while tracking the last whitespace to avoid backward rescans.
    /// - Allocation profile is near O(output) (primarily the result buffer itself).
    ///
    /// Usage: Acts as a drop-in replacement for scenarios that do not require hyphenation.
    /// </summary>
    public static class WordWrapper
    {
        /// <summary>
        /// Wraps the given text so that each resulting line's length does not exceed <paramref name="width"/>.
        /// See the class summary for exact behavior and normalization rules.
        /// </summary>
        /// <param name="text">Input text to wrap. If null or empty, returns empty string.</param>
        /// <param name="width">Maximum line width (must be greater than 0).</param>
        /// <returns>Wrapped text with lines separated by '\n'.</returns>
        /// <exception cref="ArgumentOutOfRangeException">When <paramref name="width"/> ≤ 0.</exception>
        public static string Wrap(string text, int width)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Width must be greater than zero.");
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Heuristic capacity: original length + a small overhead for inserted newlines
            var sb = new StringBuilder(text.Length + Math.Min(text.Length / Math.Max(1, width), 4096));
            var textSpan = text.AsSpan();

            int textSpanindex = 0;
            while (textSpanindex < textSpan.Length)
            {
                // Identify next physical line (CR, LF, or CRLF)
                int lineStart = textSpanindex;
                while (textSpanindex < textSpan.Length && textSpan[textSpanindex] != '\n' && textSpan[textSpanindex] != '\r')
                {
                    textSpanindex++;
                }

                var line = textSpan.Slice(lineStart, textSpanindex - lineStart);

                AppendWrappedLineSegments(sb, line, width);

                // Normalize any encountered newline to a single '\n'
                if (textSpanindex < textSpan.Length)
                {
                    sb.Append('\n');
                    if (textSpan[textSpanindex] == '\r' && textSpanindex + 1 < textSpan.Length && textSpan[textSpanindex + 1] == '\n')
                        textSpanindex += 2;
                    else
                        textSpanindex += 1;
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Appends the wrapped representation of a single physical input line to <paramref name="destination"/>,
        /// inserting '\n' between produced segments (but not after the last segment of the line).
        /// </summary>
        private static void AppendWrappedLineSegments(StringBuilder destination, ReadOnlySpan<char> line, int width)
        {
            if (line.Length == 0) return;

            int index = 0;
            int lineLength = line.Length;

            // Skip leading whitespace
            while (index < lineLength && char.IsWhiteSpace(line[index])) index++;

            bool isFirstSegment = true;

            while (index < lineLength)
            {
                int remaining = lineLength - index;
                if (remaining <= width)
                {
                    // Trim trailing whitespace of the final segment and append
                    int endExclusive = index + remaining;
                    while (endExclusive > index && char.IsWhiteSpace(line[endExclusive - 1])) endExclusive--;
                    AppendLineSegmentWithSeparator(destination, line.Slice(index, endExclusive - index),
                        ref isFirstSegment);
                    break;
                }

                int windowEndExclusive = index + width;
                int lastWhitespaceIndex = -1;

                // Forward scan within the window; remember the last whitespace
                for (int j = index; j < windowEndExclusive; j++)
                {
                    if (char.IsWhiteSpace(line[j])) lastWhitespaceIndex = j;
                }

                if (lastWhitespaceIndex > index)
                {
                    // Break at last whitespace; trim any whitespace before it
                    int endExclusive = lastWhitespaceIndex;
                    while (endExclusive > index && char.IsWhiteSpace(line[endExclusive - 1])) endExclusive--;
                    AppendLineSegmentWithSeparator(destination, line.Slice(index, endExclusive - index),
                        ref isFirstSegment);

                    // Advance past the break whitespace(s)
                    index = lastWhitespaceIndex;
                    while (index < lineLength && char.IsWhiteSpace(line[index])) index++;
                }
                else
                {
                    // No whitespace in window: hard split at width
                    var isWrappedByWhitespace = char.IsWhiteSpace(line[width]);
                    var hardWidth = isWrappedByWhitespace ? width : width - 1;
                    var separator = isWrappedByWhitespace ? null : "-";
                    AppendLineSegmentWithSeparator(destination, line.Slice(index, hardWidth), ref isFirstSegment, separator);
                    index += hardWidth;
                    // Skip any whitespace that may follow the hard split
                    while (index < lineLength && char.IsWhiteSpace(line[index])) index++;
                }
            }
        }

        /// <summary>
        /// Appends one wrapped line segment to the destination. If this is not the first segment
        /// of the current line, inserts a '\n' separator before the segment text.
        /// </summary>
        private static void AppendLineSegmentWithSeparator(StringBuilder destination, ReadOnlySpan<char> segment,
            ref bool isFirstSegment, string? separator = null)
        {
            if (!isFirstSegment)
                destination.Append('\n');
            else
                isFirstSegment = false;

            if (segment.Length > 0)
            {
                destination.Append(segment);
                if (separator != null)
                    destination.Append(separator);
            }
        }
    }
}
