using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class CourierAnimation
    {
        bool feedbackReady,feedbackDiving,feedbackQualified;
        float feedbackStun;
        int feedbackCheckpoint,feedbackBlooms;
        Vector3 feedbackPosition;
        public void ResetFeedback(){feedbackReady=false;}
        void UpdateFeedback(bool landed)
        {
            var game=MatchDirector.Instance;if(!motor||!game)return;
            int blooms=game.Course?.Collection?game.Course.Collection.Points(motor.Id):0;
            bool continuous=feedbackReady&&(motor.transform.position-feedbackPosition).sqrMagnitude<16;
            if(continuous&&WorldFeedback.Available) {
                var position=motor.transform.position;bool local=motor.IsLocalHuman;
                if(motor.Active&&game.Phase==MatchPhase.Playing) {
                    if(landed) {
                        WorldFeedback.Show(FeedbackBurst.Land,position,GameCatalog.Cream,Mathf.Clamp(-lastVertical/12,.6f,1.2f),local);
                        // Only the player's own landings are audible; a crowded round would
                        // otherwise be a wall of thuds, and the voice cap would eat real cues.
                        if(local&&lastVertical<-6)game.Sound?.Play(SoundCue.Land);
                    }
                    else if(wasGrounded&&!motor.Grounded&&motor.Velocity.y>1)WorldFeedback.Show(FeedbackBurst.Jump,position,GameCatalog.Cream,1,local);
                    if(motor.IsDiving&&!feedbackDiving)WorldFeedback.Show(FeedbackBurst.Dive,position,GameCatalog.Cream,.8f,local);
                    if(motor.Stun>0&&feedbackStun<=0)WorldFeedback.Show(FeedbackBurst.Impact,position,GameCatalog.Orange,1,local);
                    if(motor.Checkpoint>feedbackCheckpoint||blooms>feedbackBlooms) {
                        WorldFeedback.Show(FeedbackBurst.Pickup,position,GameCatalog.Mint,1,local);
                        if(local&&blooms>feedbackBlooms)game.Sound?.Play(SoundCue.Pickup);
                    }
                }
                if(motor.Qualified&&!feedbackQualified)WorldFeedback.Show(FeedbackBurst.Qualify,position,GameCatalog.Mint,1.2f,local);
            }
            feedbackReady=true;feedbackPosition=motor.transform.position;feedbackDiving=motor.IsDiving;
            feedbackStun=motor.Stun;feedbackCheckpoint=motor.Checkpoint;feedbackBlooms=blooms;feedbackQualified=motor.Qualified;
        }
    }
}
