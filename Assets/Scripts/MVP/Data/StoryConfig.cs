using System;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Příběh (A9): deníky v kobce, co říkají lidé ve vesnici a závěr. Texty jsou anglicky, čeština je v CzechTexts.</summary>
    [CreateAssetMenu(menuName = "TFC/Story Config", fileName = "StoryConfig")]
    public class StoryConfig : ScriptableObject
    {
        [Serializable]
        public class Diary
        {
            public string id;
            [Tooltip("Na kterém patře leží, dokud ho hráč nenajde.")]
            public int floor;
            public string title;
            [TextArea(3, 8)] public string text;
        }

        [Serializable]
        public class Line
        {
            [Tooltip("Kolik deníků musí hráč mít.")]
            public int diaries;
            [Tooltip("Jen po porážce pána zla.")]
            public bool afterEnd;
            [TextArea(2, 6)] public string text;
        }

        [Serializable]
        public class Talk
        {
            public TalkerId who;
            [Tooltip("Od první po poslední, řekne se ta nejzazší, na kterou hráč má.")]
            public Line[] lines = new Line[0];
        }

        public Diary[] diaries = new Diary[0];
        public Talk[] talks = new Talk[0];
        [TextArea(3, 8)] public string[] ending = new string[0];
        [Tooltip("Jak daleko od dveří, schodů a truhel deník leží.")]
        public float diaryClearance = 2f;

        /// <summary>Deník, který na patře ještě čeká, nebo null.</summary>
        public Diary WaitingOn(int floor, StoryState s) => diaries.FirstOrDefault(d => d.floor == floor && !s.Has(d.id));
        public Diary Find(string id) => diaries.FirstOrDefault(d => d.id == id);

        /// <summary>Co teď člověk řekne; <paramref name="key"/> je označení věty pro „tohle už hráč slyšel“.</summary>
        public string Says(TalkerId who, StoryState s, out string key)
        {
            if (who == TalkerId.Archer && s.Has("vera_3") && !s.HasHeard("vera_words_returned"))
            {
                key = "vera_words_returned";
                return Loc.T("That is Vera's hand. Thank you for bringing her last words home. I thought I would never read them.");
            }
            if (who == TalkerId.Knight && s.HasHeard("tomas_rested") && !s.HasHeard("tomas_remembered"))
            {
                key = "tomas_remembered";
                return Loc.T("Tomas can rest now. I will tell the lads what you did for him.");
            }
            key = null;
            var talk = talks.FirstOrDefault(t => t.who == who);
            if (talk == null) return null;
            int i = StoryRules.CurrentLine(talk.lines.Select(l => new TalkGate(l.diaries, l.afterEnd)).ToArray(), s);
            if (i < 0) return null;
            key = who + ":" + i;
            return Loc.T(talk.lines[i].text);
        }

        /// <summary>Má člověk něco, co hráč ještě neslyšel?</summary>
        public bool HasNews(TalkerId who, StoryState s) => Says(who, s, out var key) != null && !s.HasHeard(key);
    }
}
