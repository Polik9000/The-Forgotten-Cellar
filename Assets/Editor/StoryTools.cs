using System.Linq;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>První naplnění příběhu (A9). Existující asset nepřepisuje, texty se pak upravují v něm (a čeština v CzechTexts).</summary>
    public static class StoryTools
    {
        private const string Path = "Assets/Data/StoryConfig.asset";

        [MenuItem("TFC/Data/Build story")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<StoryConfig>(Path) != null) return;
            var s = ScriptableObject.CreateInstance<StoryConfig>();
            s.diaries = new[]
            {
                Diary("jonas_1", 1, "Jonas, the baker's son", "My master gave me a map on my last day. He said the house is mine now. I only want to see what is under the stairs. I will be home by supper."),
                Diary("jonas_2", 2, "Jonas, a torn page", "The passage I came through is a wall now. I marked it with chalk. The chalk is still there. The passage is not."),
                Diary("vera_1", 3, "Vera, the archer's sister", "The rats were worse than the wolves at home. Something old keeps waking them. Near the surface it only bends animals. Deeper down it must do more."),
                Diary("vera_2", 5, "Vera, second page", "Everyone here had a map. I found four of them in the elven halls. Four teachers, four pupils, and all the maps drawn by the same hand."),
                Diary("elves", 6, "Elven inscription", "We dug the well from the stone of our own temple. What is drawn up through it reaches the light, and his curse lets go. Do not carry it down again."),
                Diary("soldier", 7, "Tomas, a soldier", "I fell today. I remember it clearly. Then I stood up and my hands were bone. He tells us where to stand. I still know my name. Write it down: Tomas."),
                Diary("order", 9, "Orders of the chapel", "Teach them little. Enough to pass the cellar, never enough to come back. Send one every autumn. The village asks no questions as long as nobody returns."),
                Diary("letter", 10, "An unsent letter", "He promised that those who serve him will not be raised. We have sent him eleven pupils. The twelfth is quick. We should have taught even less."),
                Diary("vera_3", 11, "Vera, the last page", "The ring has dragged me home nine times. He moves the earth, so I never found the same way twice, but he himself never moves.\n\nI left the ring on the first step for whoever comes next. This time I stay until he falls. If you are reading this, I did not make it. Finish it."),
            };
            s.talks = new[]
            {
                Talk(TalkerId.Tracker,
                    (0, false, "That house? Stay away from it. People with maps go in. I follow trails for a living and I never found one coming out."),
                    (3, false, "Walls that move? So that is why the trails end in bare rock. Somebody shifts the ground down there so that nobody learns the way."),
                    (6, false, "It is always the same hand. Go down until you reach a place that never changes. He will be sitting there."),
                    (0, true, "I walked past the house today. First quiet ground in thirty years. And one trail that leads out again.")),
                Talk(TalkerId.Fence,
                    (0, false, "A map? I buy those. Someone brings me the same one every year. Funny thing, it is never the same person."),
                    (3, false, "All right. Four people pay me to keep quiet. A guild master, an archmage, a commander and a hunter. Same black wax on every purse."),
                    (6, false, "Your own teacher sold you. Ten coins a pupil, I saw the book. I am not proud that I said nothing."),
                    (0, true, "No more black wax. Business is worse and I sleep better. I almost gave you a discount.")),
                Talk(TalkerId.Knight,
                    (0, false, "I knew a commander once. Fine speeches. His recruits never came home and he never asked why."),
                    (3, false, "Bone soldiers with our crest? Then those are our boys. He marched them down there himself."),
                    (6, false, "The dead down there did not choose it. Put them down gently if you can. And the one who raised them, not gently at all."),
                    (0, true, "I buried a crest under the oak today. One for all of them. Thank you.")),
                Talk(TalkerId.Archer,
                    (0, false, "Animals come out of that cellar wrong. Rats as big as dogs. I shoot what comes out and I do not go in."),
                    (3, false, "Near the surface he can only twist beasts. Deep down he is strong enough to lift the dead. Every floor brings you closer to his hand."),
                    (6, false, "Vera was my sister. She had a map too. If you find her last page, bring me the words."),
                    (0, true, "Vera left that ring on the step for whoever came next. I am glad it was you.")),
                Talk(TalkerId.Mage,
                    (0, false, "Every archmage says his pupils finish their studies. Ask one where they live now. Go on, ask."),
                    (3, false, "A ring that drags you home? That is older than the curse. It saves whoever wears it and guards plain metal. That is why your coins stay with you."),
                    (6, false, "A necromancer keeps his strength in others and heals through them. Cut the thread first. Then strike him."),
                    (0, true, "The spell is broken, but the stones have learned to move. It will take years before they stop.")),
                Talk(TalkerId.Priest,
                    (0, false, "We pray for those who went into the house. The list is long. People here would rather not hear it read."),
                    (3, false, "It is true. We knew. Whoever has a map disappears, and we looked at our shoes. That is why they look at you that way."),
                    (6, false, "The dead cannot rest while he sits on that throne. End it and I will read the whole list aloud."),
                    (0, true, "I read the names aloud this morning. The whole village stood there. It took until noon.")),
                Talk(TalkerId.Guard,
                    (0, false, "Another one with a map. I have a list of people like you. Nobody on it came back."),
                    (3, false, "You keep coming back. It makes people nervous. The ones before you simply vanished."),
                    (0, true, "Nobody gave the order, but the lads salute when you pass. Do not let it go to your head.")),
                Talk(TalkerId.Disenchanter,
                    (0, false, "The curse does not want things, it wants the dead. While you live, your loot is yours. If you fall, the cellar takes back what belongs to it."),
                    (4, false, "The village well is made of the same stone as my table. The curse cannot pass through it. Whoever dug it knew what lies below."),
                    (0, true, "The curse is thinner now. It still takes things from the fallen, out of old habit. But nobody feeds it anymore.")),
            };
            s.ending = new[]
            {
                "The dark lord falls from his throne. For the first time in a hundred years, the earth stands still.",
                "All over the cellar, bones lie down. Bakers, soldiers, pupils with maps in their pockets. Nobody tells them to get up again.",
                "The ring is warm, but it does not pull. You climb the stairs on your own, every single one, and step out into the morning.",
                "The village is waiting by the house. Nobody asks what you sold or what you stole. The priest opens a long list and begins to read the names.",
                "The map is still in your pocket. You could give it to someone.\n\nYou drop it into the well.\n\nTHE END. The cellar still stands and things still crawl in it. You can go down whenever you like.",
            };
            AssetDatabase.CreateAsset(s, Path);
        }

        private static StoryConfig.Diary Diary(string id, int floor, string title, string text) => new StoryConfig.Diary { id = id, floor = floor, title = title, text = text };

        private static StoryConfig.Talk Talk(TalkerId who, params (int diaries, bool afterEnd, string text)[] lines) =>
            new StoryConfig.Talk { who = who, lines = lines.Select(l => new StoryConfig.Line { diaries = l.diaries, afterEnd = l.afterEnd, text = l.text }).ToArray() };
    }
}
