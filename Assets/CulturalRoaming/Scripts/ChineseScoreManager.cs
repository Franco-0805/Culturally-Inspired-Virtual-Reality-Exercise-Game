using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>One session score: Karma. Qi is managed separately as stamina.</summary>
    public sealed class ChineseScoreManager : MonoBehaviour
    {
        public bool Morning{get;private set;} public bool Evening{get;private set;}
        public int Fish{get;private set;} public bool Noodles{get;private set;} public bool Mandarin{get;private set;}
        public int Onions{get;private set;} public bool ArenaStarted{get;private set;} public bool ArenaCompleted{get;private set;} public bool ArenaWon{get;private set;}
        public bool TimeExpired{get;private set;} public bool ExitedEarly{get;private set;} public bool FortuneDrawn{get;private set;}
        public bool Running{get;private set;} public float Elapsed{get;private set;}
        public float Karma{get;private set;}=10;
        struct Change{public string reason;public float amount;public Change(string r,float a){reason=r;amount=a;}}
        bool atePungentFood;
        // This exhibit follows the list in the City of Ten Thousand Buddhas' commentary on the Śūraṅgama Sūtra, vol. 7.
        const string PungentFoodExplanation = "<b>WHAT ARE THE FIVE PUNGENT FOODS?</b>\n"
            + "In some Buddhist traditions, these are strong-smelling plants avoided during religious practice. "
            + "This temple's list is garlic, onions, leeks, scallions, and shallots. The list varies by tradition. "
            + "Abstaining is a form of restraint that supports calm and focus during worship and meditation.";

        readonly List<Change> changes=new List<Change>();readonly HashSet<string> portraits=new HashSet<string>();
        public int PortraitCount=>portraits.Count;
        public int ArenaPoints=>(ArenaStarted?5:0)+(ArenaCompleted?10:0)+(ArenaWon?15:0);
        public int Earned=>Mathf.RoundToInt(changes.Where(c=>c.amount>0).Sum(c=>c.amount));
        public int Penalty=>Mathf.RoundToInt(-changes.Where(c=>c.amount<0).Sum(c=>c.amount));
        public int Total=>Mathf.RoundToInt(Karma);
        public void Begin(){TimeExpired=ExitedEarly=FortuneDrawn=atePungentFood=false;Morning=Evening=Noodles=Mandarin=ArenaStarted=ArenaCompleted=ArenaWon=false;Fish=Onions=0;Elapsed=0;portraits.Clear();changes.Clear();Karma=10;Running=true;}
        public void Stop(){End(false);}
        public void End(bool timeout){if(!Running)return;TimeExpired=timeout;ExitedEarly=!timeout;Running=false;}
        public void Fortune(){if(Running)FortuneDrawn=true;}
        public string Status=>TimeExpired?"TIME LIMIT REACHED":ExitedEarly?"EXITED EARLY":"IN PROGRESS";
        public string Unfinished()
        {
            var rows = new List<string> { "ACTIVITY CHECKLIST", "" };
            AddActivity(rows, "Morning devotion", Morning);
            AddActivity(rows, "Evening devotion", Evening);
            AddActivity(rows, $"Wooden fish ({Fish} strikes)", Fish > 0);
            AddActivity(rows, "Vegetarian noodles", Noodles);
            AddActivity(rows, "Mandarin", Mandarin);
            AddActivity(rows, "Sun Yat-sen introduction", portraits.Contains("Portrait Frame"));
            AddActivity(rows, "Chiang Kai-shek introduction", portraits.Contains("Portrait Frame 2"));
            AddActivity(rows, "Chiang Ching-kuo introduction", portraits.Contains("Portrait Frame 3"));
            AddActivity(rows, "Arena duel", ArenaCompleted);
            AddActivity(rows, "Arena victory", ArenaWon);
            AddActivity(rows, "Fortune stick", FortuneDrawn);
            rows.Add("\nStatus recorded at exit. Unfinished activities do not add extra deductions.");
            return string.Join("\n", rows);
        }
        static void AddActivity(List<string> rows, string name, bool done)
        { rows.Add((done ? "<color=#A9D8BB>COMPLETED</color>" : "<color=#E7C795>NOT COMPLETED</color>") + " · " + name); }
        public void Advance(float seconds){if(Running)Elapsed=Mathf.Min(ChineseTrackSchedule.RoundSeconds,Elapsed+Mathf.Max(0,seconds));}
        public void AdjustKarma(float amount,string reason){if(!Running)return;float before=Karma;Karma=Mathf.Max(0,Karma+amount);float actual=Karma-before;if(Mathf.Abs(actual)>.0001f)changes.Add(new Change(reason,actual));}
        public void Prayer(float minute){if(!Running)return;if(minute>=ChineseTrackSchedule.MorningStart&&minute<ChineseTrackSchedule.MorningEnd&&!Morning){Morning=true;AdjustKarma(15,"Morning devotion");}if(minute>=ChineseTrackSchedule.EveningStart&&minute<ChineseTrackSchedule.EveningEnd&&!Evening){Evening=true;AdjustKarma(15,"Evening devotion");}}
        public void Strike(){if(!Running)return;Fish++;AdjustKarma(1,"Wooden fish practice");}
        internal void Food(ChineseFoodKind kind)
        {
            if (!Running) return;

            switch (kind)
            {
                case ChineseFoodKind.Onion:
                    Onions++;
                    atePungentFood = true;
                    AdjustKarma(-2, "Onions eaten (temple vegetarian practice)");
                    break;
                case ChineseFoodKind.Garlic:
                    atePungentFood = true;
                    AdjustKarma(-2, "Garlic eaten (temple vegetarian practice)");
                    break;
                case ChineseFoodKind.Noodles when !Noodles:
                    Noodles = true;
                    AdjustKarma(5, "Vegetarian noodles");
                    break;
                case ChineseFoodKind.Mandarin when !Mandarin:
                    Mandarin = true;
                    AdjustKarma(5, "Mandarin");
                    break;
            }
        }
        public void Portrait(string name){if(!Running||(name!="Portrait Frame"&&name!="Portrait Frame 2"&&name!="Portrait Frame 3")||!portraits.Add(name))return;AdjustKarma(5,(name=="Portrait Frame"?"Sun Yat-sen":name=="Portrait Frame 2"?"Chiang Kai-shek":"Chiang Ching-kuo")+" introduction");}
        public void DuelFinished(bool completed,bool won){if(!Running||!completed)return;if(!ArenaCompleted){ArenaStarted=ArenaCompleted=true;AdjustKarma(15,"Completed arena round");}if(won&&!ArenaWon){ArenaWon=true;AdjustKarma(15,"Arena victory");}}
        public string Breakdown()=> $"{Status}   |   {Mathf.FloorToInt(Elapsed)/60:00}:{Mathf.FloorToInt(Elapsed)%60:00} / 08:00\n\nSTARTING KARMA   10\nKARMA EARNED   +{Earned}\nKARMA LOST   -{Penalty}\n\nFINAL KARMA / SCORE   {Total}\n\nMorning devotion   {(Morning?"Completed":"Not completed")}\nEvening devotion   {(Evening?"Completed":"Not completed")}\nWooden fish strikes   {Fish}\nIntroductions read   {PortraitCount}\nArena   {(ArenaWon?"Won":ArenaCompleted?"Completed":"Not completed")}\n\nQi is stamina; it is not a separate score.";
        public string Reasons()
        {
            var lines = new List<string> { "KARMA CHANGES" };
            if (changes.Count == 0) lines.Add("No Karma changes this visit.");
            foreach (var group in changes.GroupBy(change => change.reason))
            {
                float amount = group.Sum(change => change.amount);
                lines.Add($"{group.Key}: {(amount >= 0 ? "+" : "")}{amount:0.#} Karma");
            }

            if (atePungentFood) lines.Add("\n" + PungentFoodExplanation);
            lines.Add("\nUncompleted activities are not extra deductions.\nQi restoration and stamina use do not alter Karma.");
            return string.Join("\n", lines);
        }
    }
}
