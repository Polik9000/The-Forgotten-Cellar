using System;
using System.IO;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Úspěchy hráče. Ukládají se do souboru vedle uložené hry. Bot a testy (bez uložené hry) a build bez poškození je nezískávají.
    /// </summary>
    public static class Achievements
    {
        private const string FileName = "achievements.txt";
        private static AchievementList list;
        private static string loadedFrom;

        private static string FilePath => GameSession.Saves == null ? null : Path.Combine(Path.GetDirectoryName(GameSession.Saves.Path) ?? "", FileName);

        public static AchievementList List
        {
            get
            {
                string path = FilePath;
                if (list != null && loadedFrom == path) return list;
                loadedFrom = path;
                try { list = AchievementList.Read(path != null && File.Exists(path) ? File.ReadAllText(path) : ""); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    // soubor drží jiný program: tentokrát prázdný seznam, příště se zkusí znovu
                    loadedFrom = null;
                    return list = new AchievementList();
                }
                return list;
            }
        }

        public static void Grant(AchievementId id)
        {
            string path = FilePath;
            if (path == null || GameSession.NoDamage) return;
            var have = List;
            if (loadedFrom == null || !have.Add(id)) return; // nepřečtený soubor by se přepsal
            try { File.WriteAllText(path, have.Write()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("[Achievements] nejde uložit: " + e.Message); }
            GameEvents.RaiseAchievementEarned();
            AchievementToast.Show(Title(id));
        }

        public static void BossDown(EnemyBehavior boss)
        {
            switch (boss)
            {
                case EnemyBehavior.Boss: Grant(AchievementId.MotherDown); break;
                case EnemyBehavior.BoneKnight: Grant(AchievementId.KnightDown); break;
                case EnemyBehavior.DarkLord:
                    Grant(AchievementId.LordDown);
                    if (GameSession.State.Difficulty == Difficulty.Hard) Grant(AchievementId.HardLord);
                    break;
                default: Grant(AchievementId.TeacherDown); break;
            }
        }

        public static string Title(AchievementId id)
        {
            switch (id)
            {
                case AchievementId.HomeAlive: return Loc.T("Home for supper");
                case AchievementId.MotherDown: return Loc.T("Pest control");
                case AchievementId.KnightDown: return Loc.T("Rest in pieces");
                case AchievementId.TeacherDown: return Loc.T("Class dismissed");
                case AchievementId.LordDown: return Loc.T("The cellar is quiet");
                case AchievementId.HardLord: return Loc.T("The hard way");
                case AchievementId.SweetDreams: return Loc.T("Sweet dreams");
                case AchievementId.NotMyFault: return Loc.T("It wasn't me");
                case AchievementId.StickyFingers: return Loc.T("Sticky fingers");
                case AchievementId.SpecialDelivery: return Loc.T("Special delivery");
                case AchievementId.ByAHair: return Loc.T("By a hair");
                case AchievementId.NotAChest: return Loc.T("That was no chest");
                case AchievementId.WrongMoment: return Loc.T("Not now");
                default: return Loc.T("Is anybody there?");
            }
        }

        public static string Text(AchievementId id)
        {
            switch (id)
            {
                case AchievementId.HomeAlive: return Loc.T("Come back from a run alive.");
                case AchievementId.MotherDown: return Loc.T("Defeat the Mother of Spiders.");
                case AchievementId.KnightDown: return Loc.T("Defeat the Bone Knight.");
                case AchievementId.TeacherDown: return Loc.T("Defeat a teacher.");
                case AchievementId.LordDown: return Loc.T("Defeat the Dark Lord.");
                case AchievementId.HardLord: return Loc.T("Defeat the Dark Lord on Hard.");
                case AchievementId.SweetDreams: return Loc.T("Hit an enemy in its sleep.");
                case AchievementId.NotMyFault: return Loc.T("Let a trap or another enemy finish your foe.");
                case AchievementId.StickyFingers: return Loc.T("Steal from a villager and get away with it.");
                case AchievementId.SpecialDelivery: return Loc.T("Pick up something you sent home by the well.");
                case AchievementId.ByAHair: return Loc.T("Come home with less than a tenth of your health.");
                case AchievementId.NotAChest: return Loc.T("Kill a mimic.");
                case AchievementId.WrongMoment: return Loc.T("Interrupt a boss with Heavy Strike.");
                default: return Loc.T("A secret. Listen to the village.");
            }
        }
    }

    /// <summary>Oznámení úspěchu nahoře na obrazovce. Přežije změnu scény a víc najednou ukáže po sobě.</summary>
    public class AchievementToast : MonoBehaviour
    {
        private const float ShowTime = 3.5f;
        private static AchievementToast instance;
        private readonly System.Collections.Generic.Queue<string> waiting = new System.Collections.Generic.Queue<string>();
        private RectTransform frame;
        private TMPro.TMP_Text title;
        private float left;

        public static void Show(string name)
        {
            if (instance == null)
            {
                var canvas = UiKit.MakeCanvas("AchievementToast", null, 7000);
                DontDestroyOnLoad(canvas.gameObject);
                instance = canvas.gameObject.AddComponent<AchievementToast>();
                var f = GameSession.Config.font;
                instance.frame = PixelUi.Panel("Frame", canvas.transform, 110, 22);
                instance.frame.anchorMin = instance.frame.anchorMax = instance.frame.pivot = new Vector2(0.5f, 1f);
                instance.frame.anchoredPosition = new Vector2(0, -70);
                PixelUi.Label(instance.frame, f, 3, 3, 104, 7, 12, TMPro.TextAlignmentOptions.Center).Localize(Loc.Key("Achievement"));
                instance.title = PixelUi.Label(instance.frame, f, 3, 10, 104, 9, 16, TMPro.TextAlignmentOptions.Center);
                foreach (var g in canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false; // nesmí brát kliky ani prsty
                instance.frame.gameObject.SetActive(false);
            }
            instance.waiting.Enqueue(name);
        }

        private void Update()
        {
            left -= Time.unscaledDeltaTime;
            if (left > 0f) return;
            bool next = waiting.Count > 0;
            frame.gameObject.SetActive(next);
            if (!next) return;
            title.text = waiting.Dequeue();
            left = ShowTime;
        }
    }
}
