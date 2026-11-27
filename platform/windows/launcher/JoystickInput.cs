using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

sealed class JoystickInput : IDisposable {
    // Bind the exact SDL shipped with the installation. Its joystick IDs and
    // axis numbering are the ones the game will use.
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr library);
    const string Sdl="SDL2.dll";
    const CallingConvention Call=CallingConvention.Cdecl;
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_SetMainReady();
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_InitSubSystem(uint flags);
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_PumpEvents();
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_FlushEvents(uint first,uint last);
    static void Update(){
        SDL_PumpEvents();
        // This editor polls snapshots and owns SDL in the launcher process.
        SDL_FlushEvents(0x600,0x65f);
    }
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_NumJoysticks();
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_IsGameController(int index);
    [DllImport(Sdl,CallingConvention=Call)] static extern Guid SDL_JoystickGetDeviceGUID(int index);
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_JoystickGetGUIDString(Guid guid,StringBuilder text,int size);
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_JoystickGetDeviceInstanceID(int index);
    [DllImport(Sdl,CallingConvention=Call)] static extern IntPtr SDL_JoystickNameForIndex(int index);
    [DllImport(Sdl,CallingConvention=Call)] static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport(Sdl,CallingConvention=Call)] static extern void SDL_JoystickClose(IntPtr stick);
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_JoystickGetAttached(IntPtr stick);
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_JoystickNumAxes(IntPtr stick);
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_JoystickNumButtons(IntPtr stick);
    [DllImport(Sdl,CallingConvention=Call)] static extern int SDL_JoystickNumHats(IntPtr stick);
    [DllImport(Sdl,CallingConvention=Call)] static extern short SDL_JoystickGetAxis(IntPtr stick,int axis);
    [DllImport(Sdl,CallingConvention=Call)] static extern byte SDL_JoystickGetButton(IntPtr stick,int button);
    [DllImport(Sdl,CallingConvention=Call)] static extern byte SDL_JoystickGetHat(IntPtr stick,int hat);
    IntPtr library,stick;
    bool initialized;
    public sealed class Device {
        public string Name,Id;
        public int Instance;
        public override string ToString(){return Name;}
    }
    public JoystickInput(string installed){
        library=LoadLibraryEx(Path.Combine(installed,Sdl),IntPtr.Zero,0x900);
        if(library==IntPtr.Zero)throw new IOException("Could not open the installed joystick driver.");
        try{
            SDL_SetMainReady();
            if(SDL_InitSubSystem(0x2000)!=0)throw new IOException("Could not start joystick detection.");
            initialized=true;
        }catch{Dispose();throw;}
    }
    public List<Device> Scan(){
        Update();var result=new List<Device>();
        for(int i=0;i<SDL_NumJoysticks();i++){
            if(SDL_IsGameController(i)!=0)continue;
            var guid=new StringBuilder(33);SDL_JoystickGetGUIDString(SDL_JoystickGetDeviceGUID(i),guid,33);
            result.Add(new Device{Id=guid.ToString(),Instance=SDL_JoystickGetDeviceInstanceID(i),
                Name=Marshal.PtrToStringAnsi(SDL_JoystickNameForIndex(i))??"USB joystick"});
        }
        return result;
    }
    public bool Select(Device device){
        if(stick!=IntPtr.Zero){SDL_JoystickClose(stick);stick=IntPtr.Zero;}
        if(device!=null){
            Update();
            for(int i=0;i<SDL_NumJoysticks();i++)
                if(SDL_JoystickGetDeviceInstanceID(i)==device.Instance){stick=SDL_JoystickOpen(i);break;}
        }
        return stick!=IntPtr.Zero;
    }
    public sealed class Sample {
        public short[] Axes;
        public byte[] Buttons,Hats;
    }
    public Sample Read(){
        Update();
        if(stick==IntPtr.Zero||SDL_JoystickGetAttached(stick)==0)return null;
        var sample=new Sample{Axes=new short[Math.Max(0,SDL_JoystickNumAxes(stick))],
            Buttons=new byte[Math.Max(0,SDL_JoystickNumButtons(stick))],Hats=new byte[Math.Max(0,SDL_JoystickNumHats(stick))]};
        for(int i=0;i<sample.Axes.Length;i++)sample.Axes[i]=SDL_JoystickGetAxis(stick,i);
        for(int i=0;i<sample.Buttons.Length;i++)sample.Buttons[i]=SDL_JoystickGetButton(stick,i);
        for(int i=0;i<sample.Hats.Length;i++)sample.Hats[i]=SDL_JoystickGetHat(stick,i);
        return sample;
    }
    public void Dispose(){
        if(stick!=IntPtr.Zero){SDL_JoystickClose(stick);stick=IntPtr.Zero;}
        if(initialized){SDL_QuitSubSystem(0x2000);initialized=false;}
        if(library!=IntPtr.Zero){FreeLibrary(library);library=IntPtr.Zero;}
    }
}
