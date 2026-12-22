using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace CalendarWeather;
public sealed partial class Services {
 readonly HttpClient http; public Services(){http=new(){Timeout=TimeSpan.FromSeconds(25)};} internal Services(HttpMessageHandler handler){http=new(handler){Timeout=TimeSpan.FromSeconds(25)};}
 internal static bool CanOpen(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&string.IsNullOrEmpty(uri.UserInfo);
 internal static bool TryOpen(string url){if(!CanOpen(url))return false;try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});return true;}catch{return false;}}
 public static void Open(string url){if(!CanOpen(url))return;if(!TryOpen(url))System.Windows.MessageBox.Show("Não foi possível abrir o navegador. Confira o aplicativo padrão do Windows.","SMT Calendar Widget");}
 async Task<JsonDocument> Get(string url,string? token=null){using var req=new HttpRequestMessage(HttpMethod.Get,url);if(token!=null)req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);using var r=await http.SendAsync(req);if(!r.IsSuccessStatusCode)throw new InvalidOperationException($"Serviço retornou HTTP {(int)r.StatusCode}.");return JsonDocument.Parse(await r.Content.ReadAsStringAsync());}
 public async Task<List<(string Name,double Lat,double Lon)>> Cities(string name){using var j=await Get("https://geocoding-api.open-meteo.com/v1/search?count=8&language=pt&format=json&name="+Uri.EscapeDataString(name));var result=new List<(string,double,double)>();if(j.RootElement.TryGetProperty("results",out var a))foreach(var e in a.EnumerateArray())result.Add(($"{e.GetProperty("name").GetString()}, {Text(e,"admin1")} · {Text(e,"country")}",e.GetProperty("latitude").GetDouble(),e.GetProperty("longitude").GetDouble()));return result;}
 public async Task<WeatherSnapshot> Weather(Settings s){
  var lat=s.Latitude.ToString(CultureInfo.InvariantCulture);var lon=s.Longitude.ToString(CultureInfo.InvariantCulture);
  using var j=await Get($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m,is_day&hourly=temperature_2m,weather_code,precipitation_probability,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&timeformat=unixtime&forecast_days=7");
  return ParseWeather(j.RootElement,s.City,DateTimeOffset.Now);
 }
 internal static WeatherSnapshot ParseWeather(JsonElement root,string city,DateTimeOffset now){
  var c=root.GetProperty("current");var d=root.GetProperty("daily");var days=new List<ForecastDay>();
  int offset=root.TryGetProperty("utc_offset_seconds",out var o)?o.GetInt32():0;
  for(int i=0;i<d.GetProperty("time").GetArrayLength();i++){
   var t=d.GetProperty("time")[i];string date=t.ValueKind==JsonValueKind.Number?DateTimeOffset.FromUnixTimeSeconds(t.GetInt64()).ToOffset(TimeSpan.FromSeconds(offset)).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture):t.GetString()!;
   days.Add(new(date,d.GetProperty("temperature_2m_min")[i].GetDouble(),d.GetProperty("temperature_2m_max")[i].GetDouble(),d.GetProperty("weather_code")[i].GetInt32(),d.GetProperty("precipitation_probability_max")[i].ValueKind==JsonValueKind.Null?0:d.GetProperty("precipitation_probability_max")[i].GetInt32()));
  }
  var hours=new List<ForecastHour>();
  if(root.TryGetProperty("hourly",out var h))for(int i=0;i<h.GetProperty("time").GetArrayLength();i++){
   var t=h.GetProperty("time")[i];if(t.ValueKind!=JsonValueKind.Number)continue;
   var at=DateTimeOffset.FromUnixTimeSeconds(t.GetInt64()).ToOffset(TimeSpan.FromSeconds(offset));
   if(at<now.AddHours(-1))continue;
   var temperature=h.GetProperty("temperature_2m")[i];var code=h.GetProperty("weather_code")[i];if(temperature.ValueKind==JsonValueKind.Null||code.ValueKind==JsonValueKind.Null)continue;
   var rain=h.GetProperty("precipitation_probability")[i];hours.Add(new(at,temperature.GetDouble(),code.GetInt32(),rain.ValueKind==JsonValueKind.Null?null:rain.GetInt32(),h.GetProperty("is_day")[i].GetInt32()==1));
  }
  return new(city,c.GetProperty("temperature_2m").GetDouble(),c.GetProperty("apparent_temperature").GetDouble(),c.GetProperty("weather_code").GetInt32(),c.GetProperty("wind_speed_10m").GetDouble(),days,now){Hours=hours,TimeZone=Text(root,"timezone"),IsDay=!c.TryGetProperty("is_day",out var day)||day.GetInt32()==1};
 }
 internal static string Text(JsonElement e,string p,string fallback="")=>e.TryGetProperty(p,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
}
