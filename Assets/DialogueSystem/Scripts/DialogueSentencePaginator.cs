
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class DialogueSentencePaginator
{
    private const float HeightPadding = 6f;

    public static List<string> BuildPages(
        TMP_Text textComponent,
        string fullText)
    {
        List<string> pages = new();

        List<string> sentences = SplitSentences(fullText);

        Vector4 margins = textComponent.margin;
        Rect rect = textComponent.rectTransform.rect;

        float width = rect.width - margins.x - margins.z;

        float height = rect.height
            - margins.y
            - margins.w
            - HeightPadding;

        if (width <= 0f || height <= 0f)
        {
            Debug.LogError(
                "DialogueSentencePaginator: invalid text area size.",
                textComponent);

            pages.Add(fullText ?? "");
            return pages;
        }

        string currentPage = "";

        foreach (string sentence in sentences)
        {
            string candidate = string.IsNullOrEmpty(currentPage)
                ? sentence
                : currentPage + " " + sentence;

            // Если предложение помещается,
            // добавляем его на текущую страницу.
            if (Fits(textComponent, candidate, width, height))
            {
                currentPage = candidate;
                continue;
            }

            // Если не помещается, сохраняем текущую страницу.
            if (!string.IsNullOrEmpty(currentPage))
                pages.Add(currentPage);

            // Переносим предложение целиком.
            currentPage = sentence;

            // Если даже отдельное предложение не помещается,
            // оставляем его целым для прокрутки.
        }

        if (!string.IsNullOrEmpty(currentPage))
            pages.Add(currentPage);

        if (pages.Count == 0)
            pages.Add("");

        return pages;
    }

    private static bool Fits(
        TMP_Text textComponent,
        string value,
        float width,
        float height)
    {
        Vector2 requiredSize = textComponent.GetPreferredValues(
            value,
            width,
            Mathf.Infinity);

        return requiredSize.y <= height;
    }

    private static List<string> SplitSentences(string source)
    {
        List<string> result = new();

        if (string.IsNullOrWhiteSpace(source))
            return result;

        source = source.Trim();
        int start = 0;

        for (int i = 0; i < source.Length; i++)
        {
            char c = source[i];

            if (!IsSentenceEnd(c))
                continue;

            // Не разделяем десятичные числа, например 3.14.
            if (c == '.' &&
                i > 0 &&
                i + 1 < source.Length &&
                char.IsDigit(source[i - 1]) &&
                char.IsDigit(source[i + 1]))
            {
                continue;
            }

            int end = i + 1;

            // Учитываем многоточия и сочетания ?!
            while (end < source.Length &&
                   IsSentenceEnd(source[end]))
            {
                end++;
            }

            // Закрывающие кавычки остаются с предложением.
            while (end < source.Length &&
                   IsClosingMark(source[end]))
            {
                end++;
            }

            // Не разбиваем, если после знака нет пробела.
            if (end < source.Length &&
                !char.IsWhiteSpace(source[end]))
            {
                continue;
            }

            string sentence =
                source.Substring(start, end - start).Trim();

            if (sentence.Length > 0)
                result.Add(sentence);

            start = end;
            i = end - 1;
        }

        // Добавляем оставшийся текст.
        if (start < source.Length)
        {
            string remaining = source.Substring(start).Trim();

            if (remaining.Length > 0)
                result.Add(remaining);
        }

        return result;
    }

    private static bool IsSentenceEnd(char c)
    {
        return c == '.' ||
               c == '!' ||
               c == '?' ||
               c == '…';
    }

    private static bool IsClosingMark(char c)
    {
        return c == '»' ||
               c == '”' ||
               c == '"' ||
               c == ')' ||
               c == ']';
    }
}
