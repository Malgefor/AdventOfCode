using System.Net;
using System.Text.RegularExpressions;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public abstract record SubmitReply;

public sealed record VerdictReply(Verdict Verdict, string Sentence) : SubmitReply;

public sealed record TooRecentlyReply(string Sentence) : SubmitReply;

public sealed record WrongLevelReply(string Sentence) : SubmitReply;

public sealed record UnreadableReply(string Problem, Option<string> Sentence) : SubmitReply;

public sealed partial class AocClient(HttpMessageHandler handler)
{
    // AoC asks automated clients to identify themselves; the repo URL does that without personal contact details.
    private const string UserAgent = "AdventOfCode.Runner (+https://github.com/Malgefor/AdventOfCode)";

    public async Task<SubmitReply> Submit(int year, int day, int part, string answer, string cookie)
    {
        using var client = new HttpClient(handler, disposeHandler: false);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://adventofcode.com/{year}/day/{day}/answer")
        {
            Content = new FormUrlEncodedContent([new("level", $"{part}"), new("answer", answer)]),
        };
        request.Headers.Add("Cookie", $"session={cookie}");
        request.Headers.UserAgent.ParseAdd(UserAgent);

        try
        {
            using var response = await client.SendAsync(request);
            return response.IsSuccessStatusCode
                ? Interpret(await response.Content.ReadAsStringAsync())
                : new UnreadableReply(DescribeFailure(response), None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return new UnreadableReply($"the request failed: {exception.Message}", None);
        }
    }

    private static SubmitReply Interpret(string page) =>
        ArticleText(page).Match<SubmitReply>(
            sentence => sentence switch
            {
                _ when sentence.Contains("That's the right answer") => new VerdictReply(Verdict.Accepted, sentence),
                _ when sentence.Contains("That's not the right answer") => new VerdictReply(
                    sentence.Contains("too high") ? Verdict.TooHigh
                    : sentence.Contains("too low") ? Verdict.TooLow
                    : Verdict.Wrong,
                    sentence),
                _ when sentence.Contains("You gave an answer too recently") => new TooRecentlyReply(sentence),
                _ when sentence.Contains("You don't seem to be solving the right level") => new WrongLevelReply(sentence),
                _ => new UnreadableReply("AoC's reply wasn't recognised", sentence),
            },
            () => new UnreadableReply("AoC's reply has no answer article", None));

    private static Option<string> ArticleText(string page) =>
        Article().Match(page) is { Success: true } match
            ? Some(WebUtility.HtmlDecode(Tag().Replace(match.Groups["text"].Value, string.Empty)).Trim())
                .Filter(text => text.Length > 0)
            : None;

    private static string DescribeFailure(HttpResponseMessage response) =>
        Optional(response.Headers.Location).Match(
            location => $"AoC redirected to {location} (HTTP {(int)response.StatusCode})",
            () => $"AoC answered HTTP {(int)response.StatusCode} {response.ReasonPhrase}");

    [GeneratedRegex(@"<main\b.*?<article\b[^>]*>(?<text>.*?)</article>", RegexOptions.Singleline)]
    private static partial Regex Article();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();
}
