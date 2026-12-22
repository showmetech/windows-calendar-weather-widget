using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace CalendarWeather;
public sealed partial class MainWindow {
 bool expandedForecast;Button? forecastToggle;
 internal static Image WeatherSymbol(int code,bool day,double size,bool light=false){
  var drawing=new DrawingGroup();bool contrast=SystemParameters.HighContrast;
  Brush sky=contrast?SystemColors.WindowTextBrush:new SolidColorBrush(light?Color.FromRgb(63,99,143):Color.FromRgb(170,195,225));
  Brush warm=contrast?SystemColors.WindowTextBrush:new SolidColorBrush(light?Color.FromRgb(156,98,5):Color.FromRgb(242,195,92));
  Brush water=contrast?SystemColors.WindowTextBrush:new SolidColorBrush(light?Color.FromRgb(32,101,165):Color.FromRgb(81,150,222));
  void Shape(string path,Brush? fill,Brush? stroke=null)=>drawing.Children.Add(new GeometryDrawing(fill,stroke==null?null:new Pen(stroke,1.6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},Geometry.Parse(path)));
  // Stable 24-unit bounds make mixed conditions align without relying on private font glyphs.
  drawing.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(new Rect(0,0,24,24))));
  bool clear=code is 0 or 1;bool partly=code==2;
  if(clear||partly){if(day){drawing.Children.Add(new GeometryDrawing(warm,null,new EllipseGeometry(new Point(partly?8:12,partly?8:12),partly?4:5,partly?4:5)));Shape("M12,2 L12,4 M12,20 L12,22 M2,12 L4,12 M20,12 L22,12 M5,5 L6.5,6.5 M17.5,17.5 L19,19 M5,19 L6.5,17.5 M17.5,6.5 L19,5",null,warm);}else Shape("M15,3 C8,1 3,8 6,14 C9,21 18,20 21,13 C14,17 9,8 15,3 Z",warm);}
  if(!clear){Shape("M6,17 C1,17 1,10 6,10 C6,4 15,3 17,9 C23,8 25,17 19,17 Z",sky);}
  if(code is 45 or 48)Shape("M3,19 L21,19 M5,22 L19,22",null,sky);
  else if(code>=95)Shape("M12,14 L9,20 L13,20 L11,24 L18,17 L14,17 L16,14 Z",warm);
  else if(code is >=71 and <=77 or 85 or 86)Shape("M7,19 L7,23 M5,21 L9,21 M16,19 L16,23 M14,21 L18,21",null,sky);
  else if(!clear&&!partly&&code!=3)Shape("M7,19 L5,23 M13,19 L11,23 M19,19 L17,23",null,water);
  drawing.Freeze();var image=new Image{Source=new DrawingImage(drawing),Width=size,Height=size,Margin=new Thickness(0,4,0,4),HorizontalAlignment=HorizontalAlignment.Center};
  AutomationProperties.SetName(image,Store.WeatherName(code));return image;
 }
 void RenderWeather(){
  bool restoreForecastFocus=forecastToggle?.IsKeyboardFocusWithin==true;
  weatherPanel.Children.Clear();
  if(weather==null){
   weatherPanel.Children.Add(Label(settings.City,14,true));
   weatherPanel.Children.Add(Label(!settings.LocationConfigured?"Escolha sua localização":busy?"Atualizando previsão…":"Previsão indisponível",16,true));
   weatherPanel.Children.Add(Button(!settings.LocationConfigured?"Configurar localização":"Tentar novamente","Configurar ou atualizar previsão",()=>{if(!settings.LocationConfigured){if(!SettingsVisible)ShowSettings();settingsPanel?.SelectPage(1);}else _=Refresh(true);}));
   return;
  }
  bool light=((SolidColorBrush)Foreground).Color.R<128;
  var card=new Border{CornerRadius=new CornerRadius(8),Padding=new Thickness(12,8,12,10),Background=SystemParameters.HighContrast?SystemColors.WindowBrush:new SolidColorBrush(light?Color.FromRgb(231,239,248):Color.FromRgb(36,48,65))};
  var content=new StackPanel();card.Child=content;weatherPanel.Children.Add(card);
  var city=Label(settings.City,14,true);city.TextWrapping=TextWrapping.NoWrap;city.TextTrimming=TextTrimming.CharacterEllipsis;city.ToolTip=settings.City;content.Children.Add(city);
  var hero=new Grid();hero.ColumnDefinitions.Add(new(){Width=GridLength.Auto});hero.ColumnDefinitions.Add(new());hero.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
  var temperature=Label($"{weather.Temperature:0}°",40,true);temperature.Margin=new Thickness(0,0,12,0);hero.Children.Add(temperature);
  var conditions=new StackPanel{VerticalAlignment=VerticalAlignment.Center};conditions.Children.Add(Label(Store.WeatherName(weather.Code),12,true));conditions.Children.Add(Label($"Sensação {weather.Feels:0}°",12));Grid.SetColumn(conditions,1);hero.Children.Add(conditions);
  var symbol=WeatherSymbol(weather.Code,weather.IsDay,30,light);Grid.SetColumn(symbol,2);hero.Children.Add(symbol);content.Children.Add(hero);
  var forecastHeader=new DockPanel();var toggle=Button(expandedForecast?"Próximas horas":"7 dias",expandedForecast?"Mostrar previsão por hora":"Mostrar previsão de sete dias",()=>{expandedForecast=!expandedForecast;Render();forecastToggle?.Focus();});forecastToggle=toggle;toggle.FontSize=12;toggle.Padding=new Thickness(6,2,6,2);toggle.MinHeight=28;DockPanel.SetDock(toggle,Dock.Right);forecastHeader.Children.Add(toggle);forecastHeader.Children.Add(Label(expandedForecast?"Previsão diária":"Próximas horas",12,true));ToolTipService.SetToolTip(forecastHeader,string.IsNullOrEmpty(weather.TimeZone)?"Previsão para a cidade selecionada":"Horários da previsão: "+weather.TimeZone);content.Children.Add(forecastHeader);
  if(expandedForecast){
   var daily=new UniformGrid{Rows=1};foreach(var day in weather.Days.Take(7)){
    var column=new StackPanel();var label=Label(DateTime.Parse(day.Date,CultureInfo.InvariantCulture).ToString("ddd",CultureInfo.GetCultureInfo("pt-BR")).TrimEnd('.'),11);column.Children.Add(label);column.Children.Add(WeatherSymbol(day.Code,true,18,light));column.Children.Add(Label($"{day.Max:0}°",12,true));column.Children.Add(Label($"{day.Min:0}°",12));column.Children.Add(Label($"{day.Rain}%",11));ToolTipService.SetToolTip(column,Store.WeatherName(day.Code)+$" · Chuva {day.Rain}%");daily.Children.Add(column);
   }content.Children.Add(daily);
  }else{
   // Use forecast-location time for labels, not the computer's timezone.
   var hours=weather.Hours.Where(h=>h.At>=DateTimeOffset.Now.AddMinutes(-59)).Take(5).ToArray();
   if(hours.Length>0){var row=new UniformGrid{Rows=1};foreach(var hour in hours){
    var column=new StackPanel();var label=Label(hour.At.ToString("HH'h'",CultureInfo.InvariantCulture),12);label.HorizontalAlignment=HorizontalAlignment.Center;column.Children.Add(label);column.Children.Add(WeatherSymbol(hour.Code,hour.IsDay,20,light));var degrees=Label($"{hour.Temperature:0}°",14,true);degrees.HorizontalAlignment=HorizontalAlignment.Center;column.Children.Add(degrees);var rain=Label(hour.Rain.HasValue?$"{hour.Rain}%":"—",12);rain.HorizontalAlignment=HorizontalAlignment.Center;column.Children.Add(rain);ToolTipService.SetToolTip(column,$"{hour.At:dd/MM HH:mm} · {Store.WeatherName(hour.Code)} · Probabilidade de chuva {(hour.Rain.HasValue?hour.Rain+"%":"indisponível")}");row.Children.Add(column);
   }content.Children.Add(row);}else content.Children.Add(Label("Previsão por hora ainda indisponível",12));
  }
  var footer=new DockPanel{Margin=new Thickness(0,6,0,0)};var credit=new TextBlock{FontSize=11,VerticalAlignment=VerticalAlignment.Center};var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Open-Meteo"));link.Click+=(_,_)=>Services.Open("https://open-meteo.com/");credit.Inlines.Add(link);DockPanel.SetDock(credit,Dock.Right);footer.Children.Add(credit);footer.Children.Add(Label($"Vento {weather.Wind:0} km/h",11));weatherPanel.Children.Add(footer);
  if(weatherError!="")weatherPanel.Children.Add(Label(weatherError,12));
  if(restoreForecastFocus)forecastToggle?.Focus();
 }
}
