using System;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
namespace CalendarWeather;

// A monotonic deadline prevents repeated unlock notifications from multiplying timers.
internal sealed class SessionPeekPolicy {
 internal bool Active {get;private set;}
 long deadline;bool initiallyPinned;
 internal bool Begin(long now,bool enabled,bool visible,bool pinned,bool settingsOpen){
  if(!enabled||settingsOpen||(visible&&!Active))return false;
  Active=true;initiallyPinned=pinned;deadline=now+10000;return true;
 }
 internal bool Expired(long now,bool pinned,bool settingsOpen){
  if((pinned&&!initiallyPinned)||settingsOpen){Cancel();return false;}
  if(!Active||now<deadline)return false;
  Cancel();return true;
 }
 internal void Cancel()=>Active=false;
}
public sealed partial class MainWindow {
 readonly SessionPeekPolicy sessionPeek=new();
 readonly DispatcherTimer sessionTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
 bool sessionTimerAttached;
 internal void StopSessionNotifications(){SystemEvents.SessionSwitch-=OnSessionSwitch;CancelSessionPeek();}
 void CancelSessionPeek(){sessionPeek.Cancel();sessionTimer.Stop();}
 void OnSessionSwitch(object sender,SessionSwitchEventArgs e){
  if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.SessionLogon)
   Dispatcher.BeginInvoke(ShowSessionPeek);
  else if(e.Reason==SessionSwitchReason.SessionLock)Dispatcher.BeginInvoke(()=>{if(sessionPeek.Active)Hide();});
 }
 internal void ShowSessionPeek(){
  if(!sessionPeek.Begin(Environment.TickCount64,settings.ShowOnSessionStart,IsVisible,settings.Pinned,SettingsVisible))return;
  if(!sessionTimerAttached){sessionTimerAttached=true;sessionTimer.Tick+=(_,_)=>{
   if(sessionPeek.Expired(Environment.TickCount64,settings.Pinned,SettingsVisible))Hide();
   if(!sessionPeek.Active)sessionTimer.Stop();
  };}
  reveal?.Dispose();bool activate=ShowActivated;ShowActivated=false;
  try{WindowState=WindowState.Normal;base.Show();}finally{ShowActivated=activate;}
  sessionTimer.Stop();sessionTimer.Start();
 }
}
