using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace CalendarWeather;
public sealed partial class SettingsPanel {
 CancellationTokenSource? connectionCancellation;TextBlock? connectionIntro;Account? pendingSyncAccount;Button? retrySyncButton;
 static TextBlock Hint(string text)=>new(){Text=text,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};
 static void Primary(Button button){button.Background=SystemColors.AccentColorBrush;button.Foreground=FluentDesign.OnAccent(SystemColors.AccentColor);}
 void SetAccountStatus(string text){bool changed=!string.Equals(accountStatus.Text,text,StringComparison.Ordinal);accountStatus.Text=text;if(changed&&text.Length>0)System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(accountStatus)?.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);}
 void ClearPendingSyncIfDisconnected(){if(pendingSyncAccount!=null&&!accounts.Contains(pendingSyncAccount)){pendingSyncAccount=null;if(retrySyncButton!=null)retrySyncButton.Visibility=Visibility.Collapsed;SetAccountStatus("");}}
 static string SyncSuccessText(Account account,MainWindow.AccountSyncResult sync){string at=(sync.UpdatedAt??DateTimeOffset.Now).ToLocalTime().ToString("HH:mm");return $"Conta autorizada ({account.Email}). Agenda atualizada às {at}: {sync.CalendarCount} {(sync.CalendarCount==1?"calendário":"calendários")}, {sync.EventCount} {(sync.EventCount==1?"evento":"eventos")}.";}
 void BuildConnections(StackPanel page,Func<string,CancellationToken,Task<Account>> authorize){
  var home=new StackPanel();var subscription=new StackPanel{Visibility=Visibility.Collapsed};page.Children.Add(home);page.Children.Add(subscription);
  var details=new StackPanel();home.Children.Add(details);connectionIntro=Hint("Conecte sua conta para ver eventos. Acesso somente de leitura.");details.Children.Add(connectionIntro);details.Children.Add(accountPanel);
  var google=ActionButton("\uE8FA","Conectar conta Google","Conectar conta Google",()=>{});google.Margin=new Thickness(0,8,0,4);google.MinHeight=36;Primary(google);home.Children.Add(google);
  Button? other=null,calendarsButton=null,retrySync=null;
  ComboBox? provider=null;
  other=ActionButton("\uE710","Adicionar assinatura ou arquivo","Adicionar assinatura ou arquivo",()=>{home.Visibility=Visibility.Collapsed;subscription.Visibility=Visibility.Visible;SetAccountStatus("");provider?.Focus();});home.Children.Add(other);
  calendarsButton=ActionButton("\uE8FD","Calendários visíveis","Calendários visíveis",()=>SelectPage(4));home.Children.Add(calendarsButton);
  retrySync=ActionButton("\uE72C","Tentar atualizar","Tentar atualizar agenda",()=>{});retrySync.Visibility=Visibility.Collapsed;retrySyncButton=retrySync;home.Children.Add(retrySync);
  var cancel=ActionButton("\uE711","Cancelar conexão","Cancelar conexão",()=>connectionCancellation?.Cancel());cancel.Visibility=Visibility.Collapsed;home.Children.Add(cancel);
  retrySync.Click+=async(_,_)=>{
   if(connectionCancellation!=null||pendingSyncAccount==null||!retrySync.IsEnabled)return;
   if(!accounts.Contains(pendingSyncAccount)){ClearPendingSyncIfDisconnected();google.Focus();return;}
   var target=pendingSyncAccount;Control nextFocus=retrySync;retrySync.IsEnabled=false;google.IsEnabled=false;
   SetAccountStatus($"Conta autorizada ({target.Email}). Atualizando agenda…");
   try{
    var sync=await main.RefreshAccountCalendar(target);if(disposed)return;
    if(!accounts.Contains(target)){pendingSyncAccount=null;retrySync.Visibility=Visibility.Collapsed;SetAccountStatus("");nextFocus=google;return;}
    if(sync.Succeeded){pendingSyncAccount=null;retrySync.Visibility=Visibility.Collapsed;SetAccountStatus(SyncSuccessText(target,sync));nextFocus=calendarsButton;}
    else{retrySync.Visibility=Visibility.Visible;SetAccountStatus($"Conta autorizada ({target.Email}), mas não foi possível atualizar a agenda agora. Autorização preservada.");nextFocus=retrySync;}
   }finally{if(!disposed){retrySync.IsEnabled=true;google.IsEnabled=true;RefreshAccounts();RefreshCalendars();nextFocus.Focus();}}
  };
  google.Click+=async(_,_)=>{
   if(App.IsDesignPreview){SetAccountStatus("Prévia isolada: conexão real desativada.");return;}
   if(connectionCancellation!=null)return;
   using var attempt=CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);connectionCancellation=attempt;
   Control nextFocus=google;
   details.Visibility=Visibility.Collapsed;retrySync.Visibility=Visibility.Collapsed;pendingSyncAccount=null;google.IsEnabled=false;other.Visibility=Visibility.Collapsed;calendarsButton.Visibility=Visibility.Collapsed;cancel.Visibility=Visibility.Visible;SetAccountStatus("No navegador, escolha sua conta Google e autorize a leitura da agenda.");cancel.Focus();
   try{
    var account=await authorize("",attempt.Token);attempt.Token.ThrowIfCancellationRequested();if(disposed)return;
    var old=accounts.FirstOrDefault(a=>a.Provider=="Google"&&string.Equals(a.Email,account.Email,StringComparison.OrdinalIgnoreCase));
    if(old!=null){account.Key=old.Key;accounts.Remove(old);}accounts.Add(account);main.AccountsChanged();
    Window.GetWindow(this)?.Activate();RefreshAccounts();SetAccountStatus($"Conta autorizada ({account.Email}). Atualizando agenda…");
    var sync=await main.RefreshAccountCalendar(account);if(disposed)return;
    if(sync.Succeeded){SetAccountStatus(SyncSuccessText(account,sync));nextFocus=calendarsButton;}
    else{pendingSyncAccount=account;retrySync.Visibility=Visibility.Visible;SetAccountStatus($"Conta autorizada ({account.Email}), mas não foi possível atualizar a agenda agora. Autorização preservada.");nextFocus=retrySync;}
   }catch(OperationCanceledException){if(!disposed)SetAccountStatus("Conexão cancelada. Você pode tentar novamente.");}
   catch(TimeoutException){if(!disposed)SetAccountStatus("A autorização expirou. Clique em Conectar conta Google para tentar novamente.");}
   catch(InvalidOperationException ex){if(!disposed)SetAccountStatus(ex.Message);}
   catch{if(!disposed)SetAccountStatus("Não foi possível conectar ao Google. Confira a internet e tente novamente.");}
   finally{connectionCancellation=null;if(!disposed){details.Visibility=Visibility.Visible;google.IsEnabled=true;other.Visibility=Visibility.Visible;calendarsButton.Visibility=Visibility.Visible;cancel.Visibility=Visibility.Collapsed;RefreshAccounts();RefreshCalendars();nextFocus.Focus();}}
  };
  var back=ActionButton("\uE72B","Voltar às contas","Voltar às contas",()=>{subscription.Visibility=Visibility.Collapsed;home.Visibility=Visibility.Visible;SetAccountStatus("");other.Focus();});subscription.Children.Add(back);
  subscription.Children.Add(Hint("Assine um calendário ou abra um .ics."));
  provider=new ComboBox{ItemsSource=new[]{"Link de assinatura","Arquivo iCalendar (.ics)"},SelectedIndex=0,Margin=new Thickness(0,0,0,8)};AutomationProperties.SetName(provider,"Tipo de assinatura");subscription.Children.Add(provider);
  var name=new TextBox{MinHeight=32,VerticalContentAlignment=VerticalAlignment.Center};AutomationProperties.SetName(name,"Nome do calendário (opcional)");subscription.Children.Add(Caption("\uE8D2","Nome (opcional)"));subscription.Children.Add(name);
  var linkLabel=Caption("\uE71B","Link HTTPS ou webcal");var link=new TextBox{MinHeight=32,Margin=new Thickness(0,4,0,4),VerticalContentAlignment=VerticalAlignment.Center};AutomationProperties.SetName(link,"Link de assinatura do calendário");subscription.Children.Add(linkLabel);subscription.Children.Add(link);
  var add=ActionButton("\uE710","Adicionar calendário","Adicionar calendário",()=>{});Primary(add);subscription.Children.Add(add);
  provider.SelectionChanged+=(_,_)=>{linkLabel.Visibility=link.Visibility=provider.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;SetAccountStatus("");};
  add.Click+=async(_,_)=>{if(!add.IsEnabled)return;add.IsEnabled=false;back.IsEnabled=false;try{
   string address=link.Text.Trim();bool local=provider.SelectedIndex==1;
   if(local){var dialog=new OpenFileDialog{Title="Abrir calendário iCalendar",Filter="Calendário (*.ics)|*.ics"};if(dialog.ShowDialog(Window.GetWindow(this)??main)!=true){SetAccountStatus("Seleção cancelada.");return;}address=dialog.FileName;}else address=Services.SubscriptionUri(address).AbsoluteUri;
   if(accounts.Any(a=>a.Provider!="Google"&&a.FeedUrl==address))throw new InvalidOperationException("Esse calendário já está conectado.");
   var label=string.IsNullOrWhiteSpace(name.Text)?"Calendário iCalendar":name.Text.Trim();var account=new Account{Provider=local?"LocalIcs":"Ics",FeedUrl=address,Email=label,SourceName=label};
   SetAccountStatus("Verificando calendário…");var snapshot=await service.Subscription(account,cancellation.Token);if(disposed)return;
   accounts.Add(account);main.snapshots[account.Key]=snapshot;Store.Save("calendar-"+account.Key+".json",snapshot);main.AccountsChanged();RefreshAccounts();RefreshCalendars();link.Clear();name.Clear();subscription.Visibility=Visibility.Collapsed;home.Visibility=Visibility.Visible;SetAccountStatus("Calendário adicionado.");calendarsButton.Focus();
  }catch(OperationCanceledException){if(!disposed)SetAccountStatus("Conexão cancelada.");}catch(InvalidOperationException ex){if(!disposed)SetAccountStatus(ex.Message);}catch{if(!disposed)SetAccountStatus("Não foi possível ler o calendário. Confira o link e o acesso.");}finally{if(!disposed){add.IsEnabled=true;back.IsEnabled=true;}}};
  accountStatus.Margin=new Thickness(0,8,0,0);accountStatus.TextWrapping=TextWrapping.Wrap;accountStatus.Style=StatusStyle();AutomationProperties.SetAutomationId(accountStatus,"AccountConnectionStatus");AutomationProperties.SetLiveSetting(accountStatus,AutomationLiveSetting.Polite);page.Children.Add(accountStatus);
 }
}
