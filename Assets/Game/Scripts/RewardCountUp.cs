using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    // Presentation only: the receipt has already been awarded by the server.
    public sealed class RewardCountUp : MonoBehaviour
    {
        Text label;
        int total,shown=-1;
        float started;
        public void Show(Text target,int amount,bool reduced)
        {
            label=target;total=amount;started=Time.unscaledTime;
            if(reduced){label.text="+"+total;enabled=false;}
            else label.text="+0";
        }
        void Update()
        {
            float t=Mathf.Clamp01((Time.unscaledTime-started)/.85f);
            int value=Mathf.RoundToInt(total*(1-Mathf.Pow(1-t,3)));
            if(value!=shown){shown=value;label.text="+"+value;}
            if(t>=1)enabled=false;
        }
    }
}
