using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RectTransform receiptPanel;
        ResultScene resultScene;
        int resultBoardPage;

        string ResultMode()=>game.IsEndless?"ENDLESS":game.IsTeamMatch?"TEAMS":game.Mode==PlayMode.GrandPrix?"GRAND PRIX":game.Mode==PlayMode.Practice?"PRACTICE":"KNOCKOUT";
        void ResultsBackground(string title,string subtitle,bool celebration)
        {
            Clear();
            if(toast)toast.transform.parent.gameObject.SetActive(false);
            var background=Rect(page,0,0,1600,900,"Results backdrop").gameObject.AddComponent<LobbyPanel>();
            background.Top=new Color(.15f,.54f,.80f);background.Bottom=new Color(.21f,.23f,.57f);background.BorderWidth=0;background.Radius=0;background.raycastTarget=false;
            // The scene lives on the backdrop so Clear() takes it down with the page.
            resultScene=background.gameObject.AddComponent<ResultScene>();resultScene.Celebration=celebration;resultScene.Reduced=game.Profile.reducedMotion;
            // Confetti for a celebration, drifting petals otherwise; both sit behind every panel.
            int pieces=celebration?26:14;
            for(int i=0;i<pieces;i++) {
                float x=40+(i*173)%1520,y=(i*137)%900;
                var spark=celebration?Box(page,x,y,i%2==0?11:7,i%2==0?20:11,i%5==0?lobbyYellow:i%5==1?mint:i%5==2?orange:i%5==3?cream:lobbyPurple)
                    :Box(page,x,y,14,18,new Color(cream.r,cream.g,cream.b,.30f));
                spark.localRotation=Quaternion.Euler(0,0,i*47%90-45);spark.name="Result decoration";resultScene.Confetti(spark);
            }
            LobbyText(page,title,65,40,1070,84,62,TextAnchor.MiddleLeft,tint:celebration?lobbyYellow:Color.white);
            var sub=LobbyText(page,subtitle,70,124,1060,52,25,TextAnchor.MiddleLeft);sub.resizeTextForBestFit=true;sub.resizeTextMinSize=18;sub.resizeTextMaxSize=25;
            var badge=LobbyPlate(page,1208,51,325,65,lobbyPurple,"Result mode");LobbyText(badge,ResultMode(),5,4,315,56,26);
        }
        // A soft disc of light behind a subject. Decorative only: never a raycast target.
        LobbyPanel StageGlow(Transform parent,float x,float y,float w,float h,Color color,float alpha,string name)
        {
            var glow=Rect(parent,x,y,w,h,name).gameObject.AddComponent<LobbyPanel>();
            glow.Top=new Color(color.r,color.g,color.b,alpha);glow.Bottom=new Color(color.r,color.g,color.b,alpha*.15f);
            glow.BorderWidth=0;glow.Radius=Mathf.Min(w,h)*.5f;glow.raycastTarget=false;
            if(resultScene)resultScene.Glow(glow);
            return glow;
        }
        // The one obvious thing to do next: the existing action, lit from behind so it reads
        // first. The button itself is unchanged, including its name and its handler.
        Button NextAction(string title,float x,float y,float w,float h,Color color,Action action,int size)
        {
            StageGlow(page,x-12,y-10,w+24,h+26,lobbyYellow,.38f,"Next action glow").Radius=34;
            return LobbyButton(page,title,x,y,w,h,color,action,size);
        }
        void ResultPortrait(int id,bool happy,string caption)
        {
            // Portrait and glow share one square: the RenderTexture is square, and a RawImage
            // has no aspect preservation, so any other shape would stretch the courier.
            StageGlow(page,57,176,672,672,happy?lobbyYellow:lobbyBlue,happy?.30f:.24f,"Result stage glow");
            var image=Rect(page,57,176,672,672,"Result character portrait").gameObject.AddComponent<RawImage>();image.raycastTarget=false;
            int paint=Array.IndexOf(GameCatalog.PaintIds,game.OutfitFor(id)?.paint);
            var color=paint>=0?GameCatalog.Paints[paint]:GameCatalog.Paints[id==game.LocalPlayerId?game.AppearancePaint:Mathf.Abs(id)%GameCatalog.Paints.Length];
            image.gameObject.AddComponent<ResultStage>().Show(image,game.OutfitFor(id),color,happy?CourierPose.Celebrate:CourierPose.Out,game.Profile.reducedMotion,true,true);
            if(resultScene)resultScene.Pop(image.rectTransform);
            var label=LobbyPlate(page,113,701,560,63,lobbyBlue,"Result courier name");
            var text=LobbyText(label,caption,14,4,532,55,28);text.resizeTextForBestFit=true;text.resizeTextMinSize=18;text.resizeTextMaxSize=28;
        }
        public void RoundResults()
        {
            if(game.IsOnline&&game.HasSimulationAuthority&&game.LocalPlayerId<0)return;
            bool passed=game.Player&&game.Player.Qualified;
            ResultsBackground(passed?"QUALIFIED!":"ROUND COMPLETE",GameCatalog.Courses[game.Course.Index].Name+"  ·  ROUND "+game.RoundNumber+" / "+game.RoundCount,passed);
            var ids=game.IsTeamMatch?game.Runners.Where(r=>r.Qualified).Select(r=>r.Id).ToArray():game.Standings.FinishOrder.ToArray();
            LobbyText(page,ids.Length+" QUALIFIED",500,174,600,50,34,tint:lobbyYellow);
            RoundLineup();
            LobbyButton(page,"HOME",65,811,305,66,lobbyBlue,game.GoHome,28);
            if(game.IsOnline)LobbyText(page,"NEXT ROUND…",820,809,715,70,25);
            else NextAction(passed||game.Mode==PlayMode.GrandPrix?"NEXT ROUND":"SPECTATE NEXT",1045,808,490,70,lobbyYellow,game.NextRound,31);
        }
        void RoundLineup()
        {
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            var runners=game.Runners.OrderBy(r=>r.Id).ToArray();
            int columns=Mathf.Min(8,Mathf.Max(1,runners.Length)),rows=Mathf.CeilToInt(runners.Length/(float)columns);
            float width=1440f/columns,height=Mathf.Min(200,500f/Mathf.Max(1,rows));
            for(int i=0;i<runners.Length;i++) {
                var runner=runners[i];bool local=runner.Id==game.LocalPlayerId;
                var cell=Rect(page,80+i%columns*width,248+i/columns*height,width-10,height-12,"Round podium "+runner.Id);
                float portrait=Mathf.Min(width-20,height-28);
                // The local courier is the hero of the lineup: lit from behind, first in the cell so
                // the pad, portrait and label all draw over it.
                if(local)StageGlow(cell,-8,-16,width+6,height+20,runner.Qualified?lobbyYellow:lobbyBlue,.34f,"Local courier spotlight");
                var pad=LobbyPlate(cell,10,height-48,width-30,25,runner.Qualified?new Color(.37f,.78f,.60f):new Color(.69f,.35f,.50f),"Podium pad");
                if(local){pad.GetComponent<LobbyPanel>().Border=lobbyYellow;pad.GetComponent<LobbyPanel>().BorderWidth=3;}
                var image=Rect(cell,(width-10-portrait)*.5f,0,portrait,portrait,"Courier portrait").gameObject.AddComponent<RawImage>();image.raycastTarget=false;
                thumbnails.Show(game.OutfitFor(runner.Id),image,false,runner.Qualified?CourierPose.Celebrate:CourierPose.Out);
                if(local)LobbyText(cell,"YOU",0,height-25,width-10,22,16,tint:lobbyYellow);
                var motion=cell.gameObject.AddComponent<RoundLineupMotion>();motion.Qualified=runner.Qualified;motion.Delay=i*.018f;motion.Reduced=game.Profile.reducedMotion;
            }
        }
        void ResultRows(int[] ids,string[] details,int currentPage,Action refresh,bool numbered,bool finalBoard=false)
        {
            if(ids.Length==0)LobbyText(page,"NO FINISHERS THIS ROUND",819,324,715,65,30);
            foreach(var entry in ids.Select((id,index)=>new{id,index}).Skip(currentPage*6).Take(6)) {
                int i=entry.index-currentPage*6;bool local=entry.id==game.LocalPlayerId;
                var row=LobbyPlate(page,818,270+i*65,716,56,local?new Color(.19f,.57f,.67f):new Color(.16f,.34f,.61f),"Result row "+entry.id);
                bool qualified=!finalBoard||game.Runners.Any(r=>r.Id==entry.id&&r.Qualified);
                LobbyText(row,numbered?(entry.index+1).ToString():qualified?"✓":"×",10,1,42,51,24,tint:qualified?lobbyYellow:Color.white);
                var name=LobbyText(row,game.NameOf(entry.id)+(local?"  (YOU)":""),62,0,380,54,22,TextAnchor.MiddleLeft);name.resizeTextForBestFit=true;name.resizeTextMinSize=17;name.resizeTextMaxSize=22;
                LobbyText(row,details[entry.index],454,1,244,51,19,TextAnchor.MiddleRight);
            }
            if(ids.Length>6) {
                LobbyButton(page,"‹",819,680,72,47,lobbyBlue,()=>{resultBoardPage--;refresh();},27).interactable=currentPage>0;
                LobbyText(page,(currentPage+1)+" / "+Mathf.CeilToInt(ids.Length/6f),1040,685,270,35,20);
                LobbyButton(page,"›",1462,680,72,47,lobbyBlue,()=>{resultBoardPage++;refresh();},27).interactable=(currentPage+1)*6<ids.Length;
            }
        }
        public void Podium()
        {
            if(game.IsOnline&&game.HasSimulationAuthority&&game.LocalPlayerId<0)return;
            bool win=game.Winner>=0&&(game.IsTeamMatch?game.WinningTeam==game.TeamOf(game.LocalPlayerId):game.Winner==game.LocalPlayerId);
            string title=game.IsEndless?"ENDLESS RUN COMPLETE":win?"VICTORY!":game.Mode==PlayMode.Practice?"PRACTICE COMPLETE":"MATCH COMPLETE";
            string subtitle=game.Winner<0?"NO FINISHERS THIS TIME":game.IsTeamMatch?"TEAM "+MatchDirector.TeamName(game.WinningTeam)+" WINS!":game.NameOf(game.Winner)+" WINS!";
            ResultsBackground(title,subtitle,win);
            int hero=game.Winner>=0?game.Winner:game.LocalPlayerId;
            ResultPortrait(hero,game.Winner>=0,game.NameOf(hero)+(game.Winner>=0?"  ·  WINNER":""));
            var summary=LobbyPlate(page,818,193,717,185,lobbyBlue,"Your match summary");
            LobbyText(summary,"YOUR RESULT",25,15,655,42,29,TextAnchor.MiddleLeft);
            string result=game.IsEndless?MatchDirector.SurvivalTime(game.SurvivalTicks(game.LocalPlayerId)):game.IsTeamMatch?(win?"WINNING TEAM":"TEAM "+MatchDirector.TeamName(game.TeamOf(game.LocalPlayerId))):game.IsCollection?game.Course.Collection.Points(game.LocalPlayerId)+" BLOOMS":game.Mode==PlayMode.GrandPrix?(game.Scores.TryGetValue(game.LocalPlayerId,out int score)?score:0)+" POINTS":win?"1ST PLACE":game.Player&&game.Player.Qualified?"FINISHED":"ELIMINATED";
            LobbyText(summary,result,25,64,660,62,43,TextAnchor.MiddleLeft,tint:lobbyYellow);
            LobbyText(summary,game.IsEndless?"DEVICE BEST  "+MatchDirector.SurvivalTime(game.Profile.endlessBestTicks):"ROUND "+game.RoundNumber+" / "+game.RoundCount+"  ·  "+GameCatalog.Courses[game.Course.Index].Name,25,139,662,30,20,TextAnchor.MiddleLeft);
            receiptPanel=LobbyPlate(page,818,407,717,250,lobbyPurple,"Match rewards");
            if(game.IsOnline) {
                ReceiptMessage("SAVING…","Collecting your rewards.");
                PollResultReceipt(navigationVersion,game.OnlineMatchId);
            } else ReceiptMessage("PRACTICE COMPLETE","Play online to earn rewards.");
            LobbyButton(page,"VIEW STANDINGS",818,689,717,65,lobbyBlue,()=>{resultBoardPage=0;FinalStandings();},27);
            LobbyButton(page,"HOME",65,811,305,66,lobbyBlue,game.GoHome,28);
            if(game.IsOnline) {
                bool publicMatch=service?.Party?.visibility=="public";
                NextAction(publicMatch?"PLAY AGAIN":"RETURN TO PARTY",1045,808,490,70,lobbyYellow,publicMatch?(Action)ReplayPublicMatch:ReturnToResultParty,30);
            }
            else NextAction("PLAY AGAIN",1045,808,490,70,lobbyYellow,game.ReplayLocalMatch,33);
        }
        void ReplayPublicMatch()
        {
            ServiceAction(async()=> {
                await service.CurrentParty();
                var room=service.Party;
                if(room!=null&&room.visibility=="public"&&(room.state=="playing"||room.state=="allocating"))
                    throw new ServiceException("RESULT_PENDING",409);
                string queue=room?.queue_key??"knockout";
                if(queue.StartsWith("event:"))await service.QueueEvent(queue.Substring(6));
                else await service.Queue(queue);
            },()=>{game.GoHome();PartyScreen();});
        }
        void ReturnToResultParty()
        {
            game.GoHome();
            // The home screen may start an account refresh. Open our retained party immediately;
            // its normal polling refreshes membership without competing for ServiceAction's busy flag.
            if(service?.Party!=null)PartyScreen();
            else if(service?.Profile!=null)ClubScreen();
        }
        void FinalStandings()
        {
            ResultsBackground("MATCH STANDINGS",ResultMode()+"  ·  "+GameCatalog.Courses[game.Course.Index].Name,false);
            ResultPortrait(game.LocalPlayerId,game.Winner>=0&&(game.IsTeamMatch?game.WinningTeam==game.TeamOf(game.LocalPlayerId):game.Winner==game.LocalPlayerId),game.NameOf(game.LocalPlayerId));
            int[] ids;string[] details;bool numbered=game.IsEndless||game.Mode==PlayMode.GrandPrix;
            if(game.IsEndless){ids=game.EndlessOrder();details=ids.Select(id=>MatchDirector.SurvivalTime(game.SurvivalTicks(id))).ToArray();}
            else if(game.Mode==PlayMode.GrandPrix){ids=game.Scores.OrderByDescending(p=>p.Value).ThenBy(p=>p.Key).Select(p=>p.Key).ToArray();details=ids.Select(id=>game.Scores[id]+" POINTS").ToArray();}
            else {ids=game.Runners.OrderByDescending(r=>r.Qualified).ThenBy(r=>game.IsTeamMatch?game.TeamOf(r.Id):game.Standings.FinishOrder.IndexOf(r.Id)).ThenBy(r=>r.Id).Select(r=>r.Id).ToArray();details=ids.Select(id=>game.IsTeamMatch?"TEAM "+MatchDirector.TeamName(game.TeamOf(id)):game.IsCollection?game.Course.Collection.Points(id)+" BLOOMS":game.Standings.IsQualified(id)?"FINISHED":"ELIMINATED").ToArray();}
            resultBoardPage=Mathf.Clamp(resultBoardPage,0,Mathf.Max(0,(ids.Length-1)/6));
            LobbyText(page,numbered?"FINAL SCOREBOARD":"FINAL ROUND COURIERS",818,196,716,55,33,TextAnchor.MiddleLeft,tint:lobbyYellow);
            ResultRows(ids,details,resultBoardPage,FinalStandings,numbered,true);
            NextAction("‹ BACK TO RESULTS",65,811,430,66,lobbyBlue,Podium,27);
        }
        void ReceiptMessage(string title,string detail)
        {
            if(!receiptPanel)return;
            for(int i=receiptPanel.childCount-1;i>=0;i--){receiptPanel.GetChild(i).gameObject.SetActive(false);Destroy(receiptPanel.GetChild(i).gameObject);}
            LobbyText(receiptPanel,title,25,18,666,49,28,TextAnchor.MiddleLeft,tint:lobbyYellow);
            Label(receiptPanel,detail,28,91,654,128,24,Color.white);
        }
        void ApplyReceipt(MatchConnection receipt)
        {
            if(receipt.state!="finished")return;
            if(receipt.visibility=="private"){ReceiptMessage("PRIVATE RUN SAVED","No rewards in private parties.");return;}
            if(!receipt.awarded){ReceiptMessage("RESULT SAVED","No reward is recorded for this match.");return;}
            ReceiptMessage("YOUR REWARDS","");
            foreach(var reward in new[]{new{Label="BOLTS",Value=receipt.reward_bolts,X=25f},new{Label="XP",Value=receipt.reward_xp,X=365f}}) {
                var box=LobbyPlate(receiptPanel,reward.X,151,322,74,lobbyBlue,"Reward "+reward.Label);
                var amount=LobbyText(box,"+"+reward.Value,15,4,148,65,37,TextAnchor.MiddleLeft,tint:lobbyYellow);
                amount.gameObject.AddComponent<RewardCountUp>().Show(amount,reward.Value,game.Profile.reducedMotion);
                LobbyText(box,reward.Label,162,6,145,61,27,TextAnchor.MiddleRight);
            }
        }
        void ReceiptMissions(MissionsResponse progress)
        {
            if(!receiptPanel)return;
            var goals=(progress.missions??Array.Empty<MissionItem>()).Where(m=>!m.claimed)
                .OrderByDescending(m=>m.progress>=m.target).ThenByDescending(m=>m.progress/(float)Mathf.Max(1,m.target)).Take(2).ToArray();
            for(int i=0;i<goals.Length;i++) {
                var m=goals[i];float x=25+i*340;
                var title=LobbyText(receiptPanel,m.title.ToUpperInvariant(),x,72,322,27,19,TextAnchor.MiddleLeft);
                title.resizeTextForBestFit=true;title.resizeTextMinSize=13;title.resizeTextMaxSize=19;
                RewardBar(receiptPanel,x,107,215,m.progress,m.target);
                LobbyText(receiptPanel,m.progress>=m.target?"READY":m.progress+" / "+m.target,x+221,101,100,31,17,tint:mint);
            }
        }
        async void PollResultReceipt(int view,string matchId)
        {
            if(service==null||string.IsNullOrEmpty(matchId))return;
            bool Current()=>!destroyed&&navigationVersion==view&&game.Phase==MatchPhase.Podium&&game.OnlineMatchId==matchId;
            try {
                for(int attempt=0;attempt<25&&Current();attempt++) {
                    var receipt=await service.Match(matchId);if(!Current())return;
                    if(receipt.state=="finished") {
                        ApplyReceipt(receipt);
                        try {
                            await service.RefreshProfile();
                            var progress=await service.Missions();
                            if(Current()&&receipt.awarded)ReceiptMissions(progress);
                        }catch(Exception){ /* Saved rewards remain valid if progression refresh is unavailable. */ }
                        return;
                    }
                    if(receipt.state=="cancelled") {ReceiptMessage("MATCH CANCELLED","No rewards were recorded for this match.");return;}
                    await Task.Delay(2000);
                }
            } catch(OperationCanceledException) {return;}
            catch(Exception) { }
            if(!Current())return;
            ReceiptMessage("RESULT NOT CONFIRMED YET","Your rewards will save automatically.");
            LobbyButton(receiptPanel,"CHECK AGAIN",388,179,297,52,lobbyBlue,()=>{ReceiptMessage("CHECKING RESULT…","Waiting for the saved match receipt.");PollResultReceipt(navigationVersion,matchId);},23);
        }
    }
}
