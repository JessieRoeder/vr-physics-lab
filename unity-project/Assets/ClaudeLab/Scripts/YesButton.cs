using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace ClaudeLab
{
    /// <summary>
    /// A "Yes, do that" button right under the reply box, so a student can agree to what Claude suggested ("Want me to
    /// drop it on the Moon?"). It can be pressed after any reply, except one ending in a question that "yes" doesn't
    /// answer ("Which one lands first?").
    /// On a headset the text box is hidden, so before this a student had to speak just to say yes.
    /// It stays on the panel the whole time, greyed out when there's nothing to agree to: hiding it would change the
    /// panel's height, and PanelMover sizes its grab bar once, at Start.
    /// ClaudeLabPanel adds this at Play time when Show Yes Button is ticked.
    /// </summary>
    [RequireComponent(typeof(ClaudeLabPanel))]
    public class YesButton : MonoBehaviour
    {
        public string label = "Yes, do that";
        [Tooltip("What the button sends to Claude.")]
        public string reply = "Yes, do that. If you gave me a choice, pick one for me.";
        public Color color = new Color(0.15f, 0.50f, 0.55f);
        public float buttonHeight = 56f;
        public float fontSize = 24f;

        ClaudeLabPanel _panel;
        Button _button;
        string _lastReply; // Claude's latest text in the current turn

        void Awake()
        {
            _panel = GetComponent<ClaudeLabPanel>();
            Build();
            if (_panel.newConversationButton != null)
                _panel.newConversationButton.onClick.AddListener(Clear);
        }

        void OnEnable()
        {
            var agent = _panel.agent;
            if (agent == null) return;
            agent.onAssistantText.AddListener(OnReply);
            agent.onBusyChanged.AddListener(OnBusy);
            agent.onError.AddListener(OnError);
        }

        void OnDisable()
        {
            var agent = _panel.agent;
            if (agent == null) return;
            agent.onAssistantText.RemoveListener(OnReply);
            agent.onBusyChanged.RemoveListener(OnBusy);
            agent.onError.RemoveListener(OnError);
        }

        // Claude can write text between tool calls too, so wait for the end of the turn and judge only the last text.
        void OnReply(string text) => _lastReply = text;

        void OnBusy(bool busy)
        {
            if (busy) _lastReply = null;
            _button.interactable = !busy && CanAgree(_lastReply);
        }

        void OnError(string message) => Clear();

        void Clear()
        {
            _lastReply = null;
            _button.interactable = false;
        }

        void OnPressed()
        {
            if (_panel.agent == null || _panel.agent.IsBusy) return;
            _button.interactable = false;
            _panel.AskText(reply);
        }

        // ---- deciding ----

        // On after any reply, grey only for a question "yes" can't answer. The first version did the opposite, looking
        // for offer phrases ("Want me to..."), and stayed grey for real offers worded another way ("I'll set it up when
        // you say go"). A press after a reply with nothing to agree to does no harm: Claude just says so.

        // A clause that opens a question for the student to answer in their own words ("Which one lands first?").
        // "When you're ready, ..." isn't one, but "When will it land?" is.
        static readonly Regex OpenClause = new Regex(
            @"^\W*((and|so|but|or|then)\s+)?(what|which|where|why|who|whose|how(?!\s+about)|when\s+(do|does|did|will|would|should|is|are))\b",
            RegexOptions.IgnoreCase);

        // Claude offering to do something: a "yes" answers this even after an open clause.
        static readonly Regex Offer = new Regex(
            @"\b(want me to|like me to|want to|like to|shall i|shall we|should i|should we|how about)\b", RegexOptions.IgnoreCase);

        // An invitation to guess needs the student's own answer ("Do you want to guess which lands first?").
        static readonly Regex GuessInvite = new Regex(
            @"\b((want|like|care|ready) to|can you|could you) (guess|predict|make a (guess|prediction)|take a guess)\b", RegexOptions.IgnoreCase);

        /// <summary>Whether "Yes, do that" makes sense after this reply: it has text, and its last question (if any) isn't an open one.</summary>
        public static bool CanAgree(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string question = LastQuestion(text);
            if (question == null) return true;
            if (GuessInvite.IsMatch(question)) return false;
            // From the last clause back: whichever comes first, an open clause or an offer, decides.
            var clauses = Regex.Split(question, @"[,;:\u2014\u2013]");
            for (int i = clauses.Length - 1; i >= 0; i--)
            {
                if (OpenClause.IsMatch(clauses[i])) return false;
                if (Offer.IsMatch(clauses[i])) return true;
            }
            return true;
        }

        /// <summary>The reply's last sentence that ends in a question mark, without Markdown or rich-text tags. Null if none does.</summary>
        static string LastQuestion(string text)
        {
            text = Regex.Replace(text, @"<[^>]+>", "");          // rich-text tags
            text = Regex.Replace(text, @"[*_`#]+", "");          // Markdown emphasis, code and headings
            // A sentence ends at . ! ? followed by a space, or at a line break. "2.5 m" doesn't split.
            var parts = Regex.Split(text, @"(?<=[.!?])[)\]""'\u201D\u2019]*\s+|\n+");
            for (int i = parts.Length - 1; i >= 0; i--)
                if (parts[i].TrimEnd(' ', '\r', ')', ']', '"', '\'', '\u201D', '\u2019').EndsWith("?")) return parts[i].Trim();
            return null;
        }

        // ---- building ----

        void Build()
        {
            _button = ClaudeLabPanel.CreateButton(transform, label, color, Color.white, buttonHeight, fontSize);
            _button.name = "Yes Do That";
            _button.interactable = false;
            _button.onClick.AddListener(OnPressed);
            // Right under the reply box, since it answers the reply.
            Transform replyBox = _panel.replyText != null ? _panel.replyText.transform.parent : null;
            if (replyBox != null && replyBox.parent == transform)
                _button.transform.SetSiblingIndex(replyBox.GetSiblingIndex() + 1);
        }
    }
}
