using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

// Pass a private test installation containing SDL2.dll. Virtual inputs exist
// only in this process. This also produces the INI used by the game-side test.
static class JoystickTests {
    const CallingConvention C=CallingConvention.Cdecl;
    [DllImport("SDL2",CallingConvention=C)] static extern int SDL_JoystickAttachVirtual(int type,int axes,int buttons,int hats);
    [DllImport("SDL2",CallingConvention=C)] static extern int SDL_JoystickDetachVirtual(int index);
    [DllImport("SDL2",CallingConvention=C)] static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport("SDL2",CallingConvention=C)] static extern void SDL_JoystickClose(IntPtr handle);
    [DllImport("SDL2",CallingConvention=C)] static extern int SDL_JoystickSetVirtualAxis(IntPtr stick,int axis,short value);
    [DllImport("SDL2",CallingConvention=C)] static extern int SDL_JoystickSetVirtualButton(IntPtr stick,int button,byte value);
    [DllImport("SDL2",CallingConvention=C)] static extern int SDL_JoystickSetVirtualHat(IntPtr stick,int hat,byte value);
    static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
    public static int Main(string[] args){
        string dir=Path.GetFullPath(args[0]);
        if(File.Exists(Path.Combine(dir,".rrpc-install")))throw new InvalidOperationException("Use a private test folder.");
        string ini=Path.Combine(dir,"RacerRevengePC.ini");
        if(File.Exists(ini))throw new IOException("The test requires an empty settings folder.");
        File.WriteAllText(ini,"[Controller1Preset5]\r\nAxes=2,1,0,3\r\n[Controls]\r\nDevice=Controller\r\nPlayer1Preset=4\r\n[KeyboardStandard]\r\nThrottle=25\r\n");
        var settings=Settings.Read(dir);
        using(var input=new JoystickInput(dir)){
            int pad=SDL_JoystickAttachVirtual(1,6,21,0);
            int raw=SDL_JoystickAttachVirtual(4,4,12,1);
            Need(raw>=0&&pad>=0,"attach");
            var devices=input.Scan();
            var device=devices.Single(d=>d.Name.Contains("Virtual"));
            Need(input.Select(device),"open raw flight stick");
            var handle=SDL_JoystickOpen(raw);var layout=new JoystickLayout(null);
            try{
                SDL_JoystickSetVirtualAxis(handle,0,-32768);SDL_JoystickSetVirtualAxis(handle,2,32767);
                var idle=input.Read();
                Action<string,string> bind=(target,expected)=>{
                    var source=JoystickLayout.Detect(target,idle,input.Read());Need(source==expected,target+" detected "+source);
                    layout.Assign(target,source);
                };
                SDL_JoystickSetVirtualAxis(handle,0,32767);bind("-lefty","a0");SDL_JoystickSetVirtualAxis(handle,0,-32768);
                SDL_JoystickSetVirtualAxis(handle,2,-32768);bind("-righty","a2~");SDL_JoystickSetVirtualAxis(handle,2,32767);
                SDL_JoystickSetVirtualButton(handle,3,1);bind("a","b3");SDL_JoystickSetVirtualButton(handle,3,0);
                SDL_JoystickSetVirtualHat(handle,0,1);bind("dpup","h0.1");SDL_JoystickSetVirtualHat(handle,0,0);
                settings.Joysticks[device.Id]=layout.Encode();
                settings.Save(dir);
                Need(Settings.Read(dir).FirstJoystick=="","normal gamepad keeps Player 1 by default");
                settings.FirstJoystick=device.Id;settings.Save(dir);
                Need(Settings.ReadJoystick(dir,device.Id)==layout.Encode(),"saved joystick map");
                var after=Settings.Read(dir);
                Need(after.Controllers.Items[0,4].Axes.SequenceEqual(new[]{2,1,0,3}),"gamepad remap preserved");
                Need(after.P1==4&&after.FirstJoystick==device.Id&&after.Device=="Controller"&&File.ReadAllText(ini).Contains("Throttle=25"),"player scheme and keyboard preserved");
                Console.WriteLine(device.Id+"="+layout.Encode());
            }finally{SDL_JoystickClose(handle);}
            SDL_JoystickDetachVirtual(raw);Need(input.Read()==null,"removed device released");SDL_JoystickDetachVirtual(pad);
        }
        return 0;
    }
}
