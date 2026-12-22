using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Threading;
namespace CalendarWeather;
internal static class DesignPreview {
 internal static async Task Run(){
  // No production accounts, tray identity, singleton, startup changes or Google calls.
  Store.Root=Path.Combine(Path.GetTempPath(),"SMTCalendarDesign",Guid.NewGuid().ToString("N"));
  Store.Save("settings.json",new Settings{SchemaVersion=3,LocationConfigured=true,AutomaticLocation=false,StartWithWindows=false,City="São Paulo · demonstração",ReduceMotion=false});
  var services=new Services(new WeatherFixture());Store.Save("weather.json",await services.Weather(new Settings{City="São Paulo · demonstração"}));
  var window=new MainWindow(services){Title="SMT Calendar Widget · prévia com dados fictícios",ShowInTaskbar=true};
  var now=DateTimeOffset.Now;window.accounts.Add(new Account{Key="demo",Email="Conta de demonstração"});
  window.snapshots["demo"]=new(new(){new("sample","demo|calendar","Demonstração","#75ACFF","Reunião de exemplo — dados fictícios",now.AddMinutes(30),now.AddHours(1),false,"")},new(){new("demo|calendar","Demonstração","#75ACFF")},now);
  App.Current.MainWindow=window;window.Show();window.Render();
  var timeout=new DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};timeout.Tick+=(_,_)=>{timeout.Stop();App.RequestExit("design-preview-timeout");};timeout.Start();
 }
}
