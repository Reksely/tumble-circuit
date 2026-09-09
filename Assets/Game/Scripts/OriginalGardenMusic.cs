using System;
using UnityEngine;

namespace TumbleCircuit
{
    // Original eight-bar composition and synthesis for Tumble Circuit.
    // No recordings, third-party melodies, samples or external assets are used.
    public static class OriginalGardenMusic
    {
        const int Rate = 22050;
        const double Beat = 60.0 / 86;
        public static AudioClip Create()
        {
            var data = new float[(int)(Rate * Beat * 32)];
            int[][] chords = { new[]{48,55,60,64}, new[]{45,52,60,64},
                new[]{53,60,65,69}, new[]{55,62,67,71},
                new[]{48,55,64,67}, new[]{45,52,60,67},
                new[]{53,60,64,69}, new[]{55,62,65,69} };
            int[] melody = {72,76,79,76, 74,72,69,72, 77,76,72,69, 71,74,79,74,
                76,79,81,79, 76,72,74,76, 77,76,72,74, 71,67,69,71};
            for(int bar=0;bar<8;bar++) {
                foreach(int note in chords[bar]) Add(data,note,bar*4,3.8,.035,false);
                Add(data,chords[bar][0]-12,bar*4,1.8,.075,false);
                Add(data,chords[bar][0]-12,bar*4+2,1.8,.055,false);
                for(int beat=0;beat<4;beat++) Add(data,melody[bar*4+beat],bar*4+beat,.85,.11,true);
            }
            var clip=AudioClip.Create("Garden Stroll - original Tumble Circuit music",data.Length,1,Rate,false);
            clip.SetData(data,0); return clip;
        }
        static void Add(float[] data,int midi,double startBeat,double lengthBeats,double gain,bool pluck)
        {
            int start=(int)(startBeat*Beat*Rate), count=(int)(lengthBeats*Beat*Rate);
            double frequency=440*Math.Pow(2,(midi-69)/12.0);
            for(int i=0;i<count&&start+i<data.Length;i++) {
                double t=(double)i/Rate, progress=(double)i/count;
                double envelope=pluck ? Math.Min(1,t/.012)*Math.Exp(-4*progress)*(1-progress)
                    : Math.Sin(Math.PI*progress)*Math.Sin(Math.PI*progress);
                double wave=Math.Sin(t*frequency*Math.PI*2)+.16*Math.Sin(t*frequency*Math.PI*4);
                data[start+i]+=(float)(gain*envelope*wave);
            }
        }
    }
}
