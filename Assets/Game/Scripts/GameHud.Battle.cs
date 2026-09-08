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
                var panel=Box(page,448+team*360,26,344,76,hudBackground);
                battleCharge[team]=LobbyText(panel,"",12,4,320,28,22,tint:MatchDirector.TeamColors[team]);
                Box(panel,12,37,320,7,new Color(.11f,.15f,.25f));battleFill[team]=Box(panel,12,37,1,7,MatchDirector.TeamColors[team]);
                battleAttack[team]=LobbyText(panel,"",12,47,320,24,17);
            }
        }
        void RefreshBattleMeters()
        {
            for(int team=0;team<2;team++)if(battleCharge[team]) {
                var s=game.Course.Battle.Side(team);int alive=game.Runners.Count(r=>r.Active&&game.TeamOf(r.Id)==team);
                battleCharge[team].text=MatchDirector.TeamName(team)+"  "+alive+"  ·  "+s.Charge+" / "+BloomBattle.AttackCost;
                battleFill[team].sizeDelta=new Vector2(320*Mathf.Clamp01(s.Charge/(float)BloomBattle.AttackCost),7);
                bool warning=game.Elapsed-s.AttackStart<BloomBattle.WarningTime;
                battleAttack[team].text=s.Attack==BattleAttack.None?"":(warning?"! ":"")+BloomBattle.AttackName(s.Attack);
                battleAttack[team].color=s.Attack==BattleAttack.None?cream:orange;
            }
            counterText.text=game.Runners.Where(r=>r.Active).Select(r=>game.TeamOf(r.Id)).Distinct().Count().ToString();
            raceLabel.text="TEAMS LEFT";
        }
    }
}
