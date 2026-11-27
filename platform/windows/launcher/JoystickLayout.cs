using System;
using System.Collections.Generic;
using System.Linq;

// Captures relative to the controls' positions when Listen was pressed.
// A throttle at idle maps to a centered PS2 stick, including after hotplug.
sealed class JoystickLayout {
    public static readonly string[] Targets={"-lefty","-righty","leftx","lefty","rightx","righty","a","b","x","y","start","back","dpup","dpdown","dpleft","dpright","leftshoulder","rightshoulder","lefttrigger","righttrigger","leftstick","rightstick"};
    public static readonly string[] Labels={"Left engine lever (twin engine)","Right engine lever (twin engine)","Left stick horizontal","Left stick vertical","Right stick horizontal","Right stick vertical","Cross / Confirm","Circle","Square","Triangle / Back","Start / Pause","Select","D-pad up","D-pad down","D-pad left","D-pad right","L1","R1","L2","R2","Left stick click","Right stick click"};
    public readonly Dictionary<string,string> Inputs=new Dictionary<string,string>();
    public int DeadZone=5;
    public JoystickLayout(string saved){
        if(String.IsNullOrEmpty(saved))return;
        var halves=saved.Split('|');int zone;
        if(halves.Length!=2||!int.TryParse(halves[0],out zone)||zone<0||zone>30)return;
        DeadZone=zone;
        foreach(string pair in halves[1].Split(',')){
            var parts=pair.Split(':');
            if(parts.Length==2&&Targets.Contains(parts[0]))Inputs[parts[0]]=parts[1];
        }
    }
    public string Encode(){
        return Inputs.Count==0?null:DeadZone+"|"+String.Join(",",Targets.Where(Inputs.ContainsKey).Select(k=>k+":"+Inputs[k]));
    }
    public void Assign(string target,string source){
        if(target.EndsWith("lefty")||target.EndsWith("righty"))Inputs.Remove(target.StartsWith("-")?target.Substring(1):"-"+target);
        Inputs[target]=source;
    }
    public static string Detect(string target,JoystickInput.Sample before,JoystickInput.Sample now){
        bool lever=target.StartsWith("-");
        bool stick=lever||target=="leftx"||target=="lefty"||target=="rightx"||target=="righty";
        if(!stick){
            for(int i=0;i<now.Buttons.Length;i++)if(now.Buttons[i]!=0&&before.Buttons[i]==0)return "b"+i;
            for(int i=0;i<now.Hats.Length;i++){
                int v=now.Hats[i];if(v!=before.Hats[i]&&(v==1||v==2||v==4||v==8))return "h"+i+"."+v;
            }
        }
        int axis=-1,delta=0;
        for(int i=0;i<now.Axes.Length;i++){
            int move=now.Axes[i]-before.Axes[i];
            if(Math.Abs(move)>Math.Abs(delta)){axis=i;delta=move;}
        }
        if(Math.Abs(delta)<15000)return null;
        bool forwardIsNegative=stick&&!lever&&target.EndsWith("y");
        return "a"+axis+((delta<0)!=forwardIsNegative?"~":"");
    }
    public static string Describe(string source){
        if(source.StartsWith("b"))return "Button "+source.Substring(1);
        if(source.StartsWith("h"))return "Hat "+source.Substring(1).Replace("."," / ");
        return "Axis "+source.Substring(1).TrimEnd('~')+(source.EndsWith("~")?" (reversed)":"");
    }
}
