using System.Text;
using System.Text.RegularExpressions;
using OpenAI.Responses;

namespace GlobalAzure.Utils;

public static class OutputHelper
{
#pragma warning disable OPENAI001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    private static string GetFormattedResponse(ResponseItem item)
    {
        var sb = new StringBuilder();
        string pattern = @"\{\s*""sessions""\s*:\s*\[[^\]]*\]\s*\}";

        if (item is MessageResponseItem messageItem)
        {
            foreach (ResponseContentPart content in messageItem.Content)
            {
                sb.AppendLine(Regex.Replace(content.Text, pattern, "").Replace("```json", "").Replace("```", "").Trim());
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }

    public static string PrintResponse(ResponseResult response)
    {
        var sb = new StringBuilder();
        foreach (var item in response.OutputItems)
        {
            string formattedResponse = GetFormattedResponse(item);
            if (!string.IsNullOrWhiteSpace(formattedResponse))
            {
                sb.AppendLine(formattedResponse);
            }
            if (formattedResponse.Length > 0)
            {
                sb.AppendLine("-----");
            }
        }
        return sb.ToString();
    }
#pragma warning restore OPENAI001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

}
