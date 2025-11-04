using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TypeWriter : MonoBehaviour
{
    public Text targetText;
    public ScrollRect scrollRect;
    public float charsPerSecond = 25f;

    private Queue<string> queue = new Queue<string>();
    private bool running = false;

    public void EnqueueLine(string line, bool immediate = false)
    {
        if (immediate) queue.Clear();
        queue.Enqueue(line);
        if (!running) StartCoroutine(ProcessQueue());
    }

    IEnumerator ProcessQueue()
    {
        running = true;
        while (queue.Count > 0)
        {
            yield return StartCoroutine(TypeLine(queue.Dequeue()));
        }
        running = false;
    }

    IEnumerator TypeLine(string full)
    {
        if (targetText.text.Length > 0 && !targetText.text.EndsWith("\n"))
            targetText.text += "\n";

        int i = 0;
        string visible = "";
        Stack<string> openTags = new Stack<string>(); // track open rich-text tags

        while (i < full.Length)
        {
            if (full[i] == '<')
            {
                int endTag = full.IndexOf('>', i);
                if (endTag != -1)
                {
                    string tag = full.Substring(i, endTag - i + 1);
                    if (tag.StartsWith("</"))
                    {
                        if (openTags.Count > 0) openTags.Pop(); // close last opened tag
                    }
                    else if (!tag.StartsWith("<br") && !tag.StartsWith("<i>") && !tag.StartsWith("</i>"))
                    {
                        openTags.Push(tag); // open a new tag (color, size, etc.)
                    }

                    visible += tag;
                    i = endTag + 1;
                    continue;
                }
            }

            visible += full[i];
            i++;

            // Reconstruct full display with currently open tags re-closed
            string render = visible;
            foreach (var tag in openTags)
                render += GetClosingTag(tag);

            targetText.text = render;
            
            AutoScrollToBottom();

            if (charsPerSecond > 0)
                yield return new WaitForSeconds(1f / charsPerSecond);
            else
                yield return null;
        }

        targetText.text = full; // ensure full correct final string
        AutoScrollToBottom();
        yield return new WaitForSeconds(0.05f);
    }

    private string GetClosingTag(string openTag)
    {
        // Turn "<color=#xxxx>" → "</color>"
        if (openTag.StartsWith("<color"))
            return "</color>";
        if (openTag.StartsWith("<size"))
            return "</size>";
        if (openTag.StartsWith("<b>"))
            return "</b>";
        if (openTag.StartsWith("<i>"))
            return "</i>";
        return "";
    }
    
    private void AutoScrollToBottom()
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
    }
}
