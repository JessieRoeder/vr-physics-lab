using System; using System.IO; using System.Linq; using System.Collections.Generic;
static class P {
  static float[] Read(string p){ var b=File.ReadAllBytes(p); int n=(b.Length-44)/2; var s=new float[n]; for(int i=0;i<n;i++) s[i]=BitConverter.ToInt16(b,44+2*i)/32768f; return s; }
  static int Main(string[] a){
    var tally=new SortedDictionary<string,int[]>();
    foreach(var f in Directory.GetFiles(a[0],"*.wav")){
      string kind=new string(Path.GetFileName(f).TakeWhile(char.IsLetter).ToArray());
      if(kind=="whole") kind=Path.GetFileName(f).Split('_')[1].TrimEnd('0','1','2','3','4','5','6','7','8','9');
      if(Path.GetFileName(f).Contains("pause60_")) kind="pause60";
      bool got=ClaudeLab.SpeechEnd.EndsMidSpeech(Read(f),1,16000);
      if(!tally.ContainsKey(kind)) tally[kind]=new int[2];
      tally[kind][0]+=got?1:0; tally[kind][1]++;
      if(a.Length>1 && ((kind.StartsWith("pause")||kind=="silence")==got)) Console.WriteLine($"  {Path.GetFileName(f)} -> {got}");
    }
    foreach(var kv in tally) Console.WriteLine($"{kv.Key,-10} flagged {kv.Value[0]}/{kv.Value[1]}");
    var mono=Read(Directory.GetFiles(a[0],"whole_pause400_s1_n0.003.wav")[0]);
    var cut=Read(Directory.GetFiles(a[0],"cut*_s1_n0.003.wav")[0]);
    float[] St(float[] m){var s=new float[m.Length*2];for(int i=0;i<m.Length;i++){s[2*i]=m[i];s[2*i+1]=m[i];}return s;}
    bool ok = ClaudeLab.SpeechEnd.EndsMidSpeech(St(cut),2,16000)==ClaudeLab.SpeechEnd.EndsMidSpeech(cut,1,16000)
           && ClaudeLab.SpeechEnd.EndsMidSpeech(St(mono),2,16000)==ClaudeLab.SpeechEnd.EndsMidSpeech(mono,1,16000)
           && !ClaudeLab.SpeechEnd.EndsMidSpeech(new float[100],1,16000)
           && !ClaudeLab.SpeechEnd.EndsMidSpeech(null,1,16000)
           && !ClaudeLab.SpeechEnd.EndsMidSpeech(new float[16000],0,16000);
    Console.WriteLine("edge checks (stereo = mono, tiny, null, 0 channels): "+(ok?"pass":"FAIL"));
    int falseAlarms=new[]{"pause","pause60","silence"}.Sum(k=>tally.TryGetValue(k,out var t)?t[0]:0);
    double caught=tally.TryGetValue("cut",out var c)?(double)c[0]/c[1]:0;
    Console.WriteLine($"false alarms on whole recordings: {falseAlarms} (want 0); mid-word cuts caught: {caught:P0} (want 85% or more)");
    return ok && falseAlarms==0 && caught>=0.85 ? 0 : 1;
  }
}
