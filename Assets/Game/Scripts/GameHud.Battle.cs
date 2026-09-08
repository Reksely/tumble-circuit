using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        readonly Text[] battleCharge=new Text[2],battleAttack=new Text[2];
        readonly RectTransform[] battleFill=new RectTransform[2];
        void BattleMeters()
        {
            for(int team=0;team<2;team++) {
                var panel=Box(page,35+team*370,192,350,91,ink);
                battleCharge[team]=Label(panel,"",16,7,318,25,18,MatchDirector.TeamColors[team]);
                Box(panel,16,39,318,10,new Color(.11f,.15f,.25f));battleFill[team]=Box(panel,16,39,1,10,MatchDirector.TeamColors[team]);
                battleAttack[team]=Label(panel,"",16,56,318,28,16,cream);battleAttack[team].resizeTextForBestFit=true;battleAttack[team].resizeTextMinSize=12;battleAttack[team].resizeTextMaxSize=16;
            }
        }
        void RefreshBattleMeters()
        {
            for(int team=0;team<2;team++)if(battleCharge[team]) {
                var s=game.Course.Battle.Side(team);int alive=game.Runners.Count(r=>r.Active&&game.TeamOf(r.Id)==team);
                battleCharge[team].text=MatchDirector.TeamName(team)+" · "+alive+" LEFT · "+s.Charge+" / "+BloomBattle.AttackCost;
                battleFill[team].sizeDelta=new Vector2(318*Mathf.Clamp01(s.Charge/(float)BloomBattle.AttackCost),10);
                bool warning=game.Elapsed-s.AttackStart<BloomBattle.WarningTime;
                battleAttack[team].text=s.Attack==BattleAttack.None?"COLLECT FLOWERS TO ATTACK":(warning?"INCOMING: ":"")+BloomBattle.AttackName(s.Attack);
                battleAttack[team].color=s.Attack==BattleAttack.None?cream:orange;
            }
            int side=game.TeamOf(game.LocalPlayerId);var me=game.Player;
            raceLabel.text="TEAM "+MatchDirector.TeamName(side)+" · "+(me&&me.Active?"FLOWERS: ATTACK · ORBS: REVIVE":"WAIT FOR YOUR TEAM'S REVIVAL ORB");
            counterText.text="TEAMS LEFT "+game.Runners.Where(r=>r.Active).Select(r=>game.TeamOf(r.Id)).Distinct().Count()+" · WAVE "+game.Course.Battle.Court(side).WaveNumber;
        }
    }
}
