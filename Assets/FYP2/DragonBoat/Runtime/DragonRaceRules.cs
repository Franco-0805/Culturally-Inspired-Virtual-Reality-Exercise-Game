using System;
using System.Collections.Generic;
using System.Linq;
using FYP2.LocalData;
using UnityEngine;
namespace FYP2.Dragon
{
    public enum DragonRaceMode{Rowing,Drumming}
    public enum DragonRacePhase{Selection,Practice,Countdown,Racing,Paused,Results}
    public enum RhythmGrade{Miss,Good,Perfect}
    [Serializable] public sealed class DragonStage
    {
        public string english,chinese,countryEn,countryZh;
        public float length,bpm,opponentSpeed;
        public DragonStage(string en,string zh,string country,string countryChinese,float metres,float tempo,float speed){english=en;chinese=zh;countryEn=country;countryZh=countryChinese;length=metres;bpm=tempo;opponentSpeed=speed;}
    }
    public static class DragonRaceRules
    {
        public static readonly DragonStage[] Stages={
            new DragonStage("Sarawak River","砂拉越河","Malaysia","马来西亚",180,68,1.9f),
            new DragonStage("Pearl River","珠江","China","中国",210,74,2.05f),
            new DragonStage("Yarra River","雅拉河","Australia","澳大利亚",240,80,2.15f),
            new DragonStage("Mekong River","湄公河","Vietnam","越南",270,86,2.22f),
            new DragonStage("River Thames","泰晤士河","London","伦敦",300,92,2.3f)};
        public static RhythmGrade Grade(float secondsFromBeat,float beatDuration)
        {float phase=Mathf.Abs(secondsFromBeat)/beatDuration;return phase<=.12f?RhythmGrade.Perfect:phase<=.27f?RhythmGrade.Good:RhythmGrade.Miss;}
        public static int UnlockedStage(string profileId=null)
        {
            try{return Mathf.Clamp(LocalGameDatabase.History("dragonboat",10000,profileId).Where(r=>r.completedStages>0&&(bool?)r.details["qualified"]==true).Select(r=>((int?)r.details["stageIndex"]??-1)+1).DefaultIfEmpty(0).Max(),0,Stages.Length-1);}catch(Exception){return 0;}
        }
        public static string Trophy(int rank)=>rank==1?"GOLD DRAGON":rank==2?"SILVER DRAGON":rank==3?"BRONZE DRAGON":"FINISHER";
        public static int Rank(float playerDistance,IReadOnlyList<float> rivals)=>1+rivals.Count(d=>d>playerDistance);
    }
}
