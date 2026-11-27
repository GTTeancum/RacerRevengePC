using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

sealed class JoystickEditor : Form {
    readonly JoystickInput input;
    readonly Func<string,string> saved;
    public readonly Dictionary<string,string> Draft;
    readonly ComboBox devices=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=255};
    public string FirstJoystick;
    readonly CheckBox first=new CheckBox{Text="Use for Player 1 at startup",AutoSize=true};
    readonly NumericUpDown zone=new NumericUpDown{Minimum=0,Maximum=30,Width=54};
    readonly ListView rows=new ListView{View=View.Details,FullRowSelect=true,HideSelection=false,MultiSelect=false,Dock=DockStyle.Fill};
    readonly Label status=new Label{Dock=DockStyle.Fill,AutoSize=true,Padding=new Padding(0,8,0,8)};
    readonly Timer timer=new Timer{Interval=35};
    JoystickInput.Sample baseline;
    JoystickLayout layout;
    string listening;
    DateTime deadline;
    JoystickInput.Device Selected{get{return devices.SelectedItem as JoystickInput.Device;}}
    string Target{get{return rows.SelectedIndices.Count==1?JoystickLayout.Targets[rows.SelectedIndices[0]]:null;}}
    static Button Button(string label,Action click){
        var b=new Button{Text=label,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(32,43,57),ForeColor=Color.WhiteSmoke};
        b.Click+=(s,e)=>click();return b;
    }
    public JoystickEditor(string installed,Dictionary<string,string> changes,string firstJoystick,Func<string,string> read){
        FirstJoystick=firstJoystick;saved=read;Draft=new Dictionary<string,string>(changes);
        Text="USB joystick bindings";Font=new Font("Segoe UI",10);Padding=new Padding(16);
        BackColor=Color.FromArgb(17,24,34);ForeColor=Color.WhiteSmoke;
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(650,545);MinimizeBox=false;MaximizeBox=false;
        var page=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6};
        for(int i=0;i<6;i++)page.RowStyles.Add(new RowStyle(i==3?SizeType.Percent:SizeType.AutoSize,i==3?100:0));
        Controls.Add(page);
        page.Controls.Add(new Label{Text=Text,AutoSize=true,Font=new Font(Font.FontFamily,20,FontStyle.Bold)},0,0);
        page.Controls.Add(new Label{Text="For split throttles, choose a Twin engine scheme in Controls. Set both levers to idle before binding.",AutoSize=true,MaximumSize=new Size(600,0)},0,1);
        var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};page.Controls.Add(bar,0,2);
        bar.Controls.Add(devices);bar.Controls.Add(Button("Refresh",Scan));
        bar.Controls.Add(new Label{Text="Dead zone (%)",AutoSize=true,Padding=new Padding(8,5,0,0)});bar.Controls.Add(zone);bar.Controls.Add(first);
        rows.Columns.Add("Game input",330);rows.Columns.Add("Joystick input",210);
        rows.BackColor=Color.FromArgb(28,39,52);rows.ForeColor=Color.WhiteSmoke;page.Controls.Add(rows,0,3);
        page.Controls.Add(status,0,4);
        var foot=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};page.Controls.Add(foot,0,5);
        foot.Controls.Add(Button("Listen",Listen));foot.Controls.Add(Button("Clear",Clear));
        foot.Controls.Add(Button("Remove mapping",RemoveMapping));
        foot.Controls.Add(Button("Cancel",()=>DialogResult=DialogResult.Cancel));foot.Controls.Add(Button("Use bindings",()=>DialogResult=DialogResult.OK));
        input=new JoystickInput(installed);
        devices.SelectedIndexChanged+=(s,e)=>Choose();
        rows.DoubleClick+=(s,e)=>Listen();rows.SelectedIndexChanged+=(s,e)=>StopListening();
        zone.ValueChanged+=(s,e)=>{if(layout!=null&&layout.DeadZone!=(int)zone.Value){layout.DeadZone=(int)zone.Value;Store();}};
        first.CheckedChanged+=(s,e)=>{
            if(layout==null||Selected==null)return;
            if(first.Checked)FirstJoystick=Selected.Id;
            else if(FirstJoystick==Selected.Id)FirstJoystick="";
            Store();
        };
        timer.Tick+=(s,e)=>Poll();Shown+=(s,e)=>Scan();
    }
    void StopListening(){timer.Stop();listening=null;baseline=null;}
    void Scan(){
        int old=Selected==null?-1:Selected.Instance;
        devices.Items.Clear();
        foreach(var device in input.Scan())devices.Items.Add(device);
        for(int i=0;i<devices.Items.Count;i++)if(((JoystickInput.Device)devices.Items[i]).Instance==old){devices.SelectedIndex=i;return;}
        if(devices.Items.Count>0)devices.SelectedIndex=0;else Choose();
    }
    void Choose(){
        StopListening();layout=null;rows.Items.Clear();
        if(!input.Select(Selected)){
            status.Text="Connect a USB joystick and click Refresh. Recognized gamepads use Controller bindings.";return;
        }
        string data;if(!Draft.TryGetValue(Selected.Id,out data))data=saved(Selected.Id);
        first.Checked=FirstJoystick==Selected.Id;
        layout=new JoystickLayout(data);zone.Value=layout.DeadZone;
        foreach(string label in JoystickLayout.Labels){var item=rows.Items.Add(label);item.SubItems.Add("");}
        Render();rows.Items[0].Selected=true;status.Text="Select a row and click Listen. Bind Confirm, Back, and the D-pad for menus.";
    }
    void Render(){
        for(int i=0;i<rows.Items.Count;i++){
            string source;rows.Items[i].SubItems[1].Text=layout.Inputs.TryGetValue(JoystickLayout.Targets[i],out source)?JoystickLayout.Describe(source):"Unbound";
        }
    }
    void Store(){Draft[Selected.Id]=layout.Encode();Render();}
    void Clear(){StopListening();if(layout!=null&&Target!=null){layout.Inputs.Remove(Target);Store();status.Text="Binding cleared.";}}
    void RemoveMapping(){StopListening();if(layout!=null){layout.Inputs.Clear();first.Checked=false;Store();status.Text="Joystick mapping removed from this draft.";}}
    void Listen(){
        StopListening();if(layout==null||Target==null)return;
        baseline=input.Read();if(baseline==null){status.Text="Joystick disconnected. Reconnect and click Refresh.";return;}
        listening=Target;deadline=DateTime.UtcNow.AddSeconds(12);timer.Start();
        status.Text=listening.StartsWith("-")?"Move this lever from idle toward full throttle.":
            listening=="leftx"||listening=="rightx"?"Move the stick right.":listening=="lefty"||listening=="righty"?"Move the stick forward.":
            "Press a button, tap a hat direction, or move an axis toward its active end.";
    }
    void Poll(){
        var now=input.Read();
        if(now==null||DateTime.UtcNow>deadline){StopListening();status.Text=now==null?"Joystick disconnected. Reconnect and click Refresh.":"No input detected. Click Listen to try again.";return;}
        var source=JoystickLayout.Detect(listening,baseline,now);if(source==null)return;
        layout.Assign(listening,source);StopListening();Store();status.Text="Bound to "+JoystickLayout.Describe(source)+".";
    }
    protected override void Dispose(bool disposing){
        if(disposing){timer.Dispose();if(input!=null)input.Dispose();}base.Dispose(disposing);
    }
}
