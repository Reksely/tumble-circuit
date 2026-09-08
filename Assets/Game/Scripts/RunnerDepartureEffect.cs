using UnityEngine;

namespace TumbleCircuit
{
    public static class RunnerDepartureEffect
    {
        public static void Show(Vector3 feet,Transform world)
        {
            if(world)WorldFeedback.Show(FeedbackBurst.Departure,feet,GameCatalog.Cream,1,true);
        }
    }
}
