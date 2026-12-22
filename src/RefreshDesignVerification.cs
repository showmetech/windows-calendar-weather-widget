using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
namespace CalendarWeather;
internal static class RefreshDesignVerification {
 internal static async Task<bool> NativeTimer(MainWindow window){
  bool pinned=window.settings.Pinned,motion=window.settings.ReduceMotion;
  try{window.settings.Pinned=false;window.settings.ReduceMotion=true;window.Hide();await Task.Delay(150);window.ShowSessionPeek();bool shown=window.IsVisible;await Task.Delay(10400);return shown&&!window.IsVisible;}
  finally{window.settings.Pinned=pinned;window.settings.ReduceMotion=motion;window.Show();}
 }
 internal static async Task<Dictionary<string,bool>> Run(){
  var results=new Dictionary<string,bool>();var policy=new SessionPeekPolicy();
  results["sessionPeekDefaultEnabled"]=new Settings().ShowOnSessionStart;
  results["sessionPeekTenSeconds"]=policy.Begin(100,true,false,false,false)&&!policy.Expired(10099,false,false)&&policy.Expired(10100,false,false)&&!policy.Expired(10200,false,false);
  policy.Begin(0,true,false,false,false);policy.Cancel();results["sessionPeekInteractionCancelsHide"]=!policy.Expired(20000,false,false);
  results["sessionPeekPreservesManualWindow"]=!policy.Begin(0,true,true,false,false)&&!policy.Begin(0,true,true,true,false);
  policy.Begin(0,true,false,false,false);policy.Begin(9000,true,true,false,false);results["sessionPeekRepeatedUnlockResetsDeadline"]=!policy.Expired(10000,false,false)&&policy.Expired(19000,false,false);
  policy.Begin(0,true,false,false,false);results["sessionPeekPinCancelsHide"]=!policy.Expired(10000,true,false)&&!policy.Active;
  results["sessionPeekHiddenPinnedStartup"]=policy.Begin(0,true,false,true,false)&&policy.Expired(10000,true,false);
  results["sessionPeekOptOutAndSettings"]=!policy.Begin(0,false,false,false,false)&&!policy.Begin(0,true,false,false,true);
  policy.Begin(0,true,false,false,false);results["sessionPeekSettingsCancelHide"]=!policy.Expired(10000,false,true)&&!policy.Active;
  var weather=await new Services(new WeatherFixture()).Weather(new Settings());
  results["hourlyWeatherUsesRealContract"]=weather.Hours.Count>=12&&weather.Hours.TrueForAll(h=>h.Rain==20&&h.Temperature==22)&&weather.TimeZone=="UTC";
  var unix=DateTimeOffset.Parse("2026-12-22T03:00:00Z").ToUnixTimeSeconds();
  using var sample=JsonDocument.Parse($$$"""{"utc_offset_seconds":-10800,"timezone":"America/Sao_Paulo","current":{"temperature_2m":22,"apparent_temperature":22,"weather_code":0,"wind_speed_10m":8,"is_day":0},"daily":{"time":[{{{unix}}}],"temperature_2m_min":[18],"temperature_2m_max":[25],"weather_code":[2],"precipitation_probability_max":[0]},"hourly":{"time":[{{{unix}}}],"temperature_2m":[22],"weather_code":[0],"precipitation_probability":[null],"is_day":[0]}}""");
  var parsed=Services.ParseWeather(sample.RootElement,"Demo",DateTimeOffset.FromUnixTimeSeconds(unix));
  results["hourlyForecastTimezoneAndMissingRain"]=parsed.Hours[0].At.Hour==0&&parsed.Hours[0].Rain==null&&!parsed.Hours[0].IsDay&&!parsed.IsDay&&parsed.Days[0].Date=="2026-12-22";
  results["weatherFluentDayNightIcons"]=MainWindow.WeatherSymbol(0,true,24).Source is System.Windows.Media.DrawingImage dayIcon&&MainWindow.WeatherSymbol(0,false,24).Source is System.Windows.Media.DrawingImage nightIcon&&dayIcon.Drawing.Bounds.Width==24&&nightIcon.Drawing.Bounds.Height==24;
  return results;
 }
}
