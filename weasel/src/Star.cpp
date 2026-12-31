#include <windows.h>
#include <imm.h>
#include <WeaselIPC.h>
#include <ResponseParser.h>
#include <StarStyle.h>
using namespace weasel;
struct Demo {
  UI ui;
  Client client;
  Status status;
  UIStyle style;
  std::wstring result;
  HWND host{};
  void place() {
    POINT p{180,145};
    ClientToScreen(host,&p);
    ui.UpdateInputPosition({p.x,p.y-30,p.x+1,p.y});
  }
  bool input(UINT key) {
    if(key && !client.ProcessKeyEvent(KeyEvent(key,0))) return false;
    std::wstring commit;
    Context ctx;
    Config cfg;
    ResponseParser parser(&commit,&ctx,&status,&cfg,&style);
    if(!client.GetResponseData(std::ref(parser))) return false;
    result+=commit;
    InvalidateRect(host,nullptr,TRUE);
    if(status.composing && !ctx.cinfo.candies.empty()) {
      ui.style()=style;
      StarStyle(ui.style());
      ui.style().inline_preedit=false;
      ui.Update(ctx,status);
      place();
      ui.Show();
    } else ui.Hide();
    return true;
  }
};
static Demo* d;
LRESULT CALLBACK proc(HWND h,UINT m,WPARAM k,LPARAM l) {
  switch(m) {
    case WM_PAINT:{
      PAINTSTRUCT ps; auto dc=BeginPaint(h,&ps);
      auto font=CreateFontW(-22,0,0,0,400,0,0,0,134,0,0,5,0,L"Microsoft YaHei UI");
      auto old=SelectObject(dc,font); SetBkMode(dc,TRANSPARENT);
      SetTextColor(dc,RGB(82,54,121));
      const wchar_t* tip=L"直接输入拼音   ·   数字选词   ·   空格确认   ·   Esc 清空";
      TextOutW(dc,38,22,tip,lstrlenW(tip));
      TextOutW(dc,180,80,d->result.c_str(),int(d->result.size()));
      SelectObject(dc,old); DeleteObject(font); EndPaint(h,&ps);return 0;}
    case WM_KEYDOWN:
      if(k>='A' && k<='Z') d->input(k+32);
      else if((k>='0' && k<='9') || k==VK_SPACE) d->input(k);
      else if(k==VK_ESCAPE) d->input(0xff1b);
      else if(k==VK_BACK) {if(!d->input(0xff08) && !d->result.empty()){d->result.pop_back();InvalidateRect(h,nullptr,TRUE);}}
      else if(k==VK_OEM_MINUS || k==VK_OEM_PLUS) d->input(k==VK_OEM_MINUS?'-':'=');
      return 0;
    case WM_MOVE: if(d->ui.IsShown()) d->place();break;
    case WM_KILLFOCUS:d->ui.Hide();break;
    case WM_SETFOCUS:if(d->status.composing && !d->ui.ctx().cinfo.candies.empty()){d->place();d->ui.Show();}break;
    case WM_CLOSE: PostQuitMessage(0);return 0;
    case WM_TIMER: PostQuitMessage(d->ui.IsShown()?0:4);return 0;
  }
  return DefWindowProc(h,m,k,l);
}
int WINAPI wWinMain(HINSTANCE inst,HINSTANCE,LPWSTR args,int) {
  SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
  CoInitialize(nullptr);
  bool check=wcsstr(args,L"--check")!=nullptr;
  Demo demo; d=&demo;
  if(!d->client.Connect()){if(!check) MessageBoxW(nullptr,L"请先启动小狼毫服务",L"星眠",0);return 2;}
  d->client.StartSession();
  if(!d->client.Echo())return 3;
  WNDCLASSW wc{};wc.lpfnWndProc=proc;wc.hInstance=inst;wc.lpszClassName=L"StarCatWeaselTrial";
  wc.hbrBackground=CreateSolidBrush(RGB(249,246,255));wc.hCursor=LoadCursor(nullptr,IDC_ARROW);
  RegisterClassW(&wc);
  HWND h=d->host=CreateWindowW(wc.lpszClassName,L"极其猫条 · 星眠   /   小狼毫原生候选窗试用",WS_OVERLAPPED|WS_CAPTION|WS_SYSMENU,220,220,1030,440,nullptr,nullptr,inst,nullptr);
  if(!h)return 5;
  ImmAssociateContext(h,nullptr);
  StarStyle(d->ui.style());
  if(!d->ui.Create(h))return 6;
  d->ui.SetCallback([](size_t* sel,size_t* hover,bool* next,bool* scroll){
    if(sel && *sel<9) PostMessage(d->host,WM_KEYDOWN,'1'+*sel,0);
    else if(hover && *hover<d->ui.ctx().cinfo.candies.size()){
      auto ctx=d->ui.ctx();
      ctx.cinfo.highlighted=int(*hover);
      d->ui.Update(ctx,d->status);
    } else if(next || scroll) PostMessage(d->host,WM_KEYDOWN,(next?*next:*scroll)?VK_OEM_PLUS:VK_OEM_MINUS,0);
  });
  ShowWindow(h,check?SW_SHOWNOACTIVATE:SW_SHOW);
  for(auto ch:std::wstring(L"jiqi"))d->input(ch);
  if(check) {
    if(!d->ui.IsShown() || d->ui.ctx().cinfo.candies.empty())return 7;
    d->input(0xff1b);
    if(d->ui.IsShown())return 8;
    for(auto ch:std::wstring(L"jiqi"))d->input(ch);
    SetTimer(h,1,2600,nullptr);
  }
  MSG msg{};while(GetMessage(&msg,nullptr,0,0)>0)DispatchMessage(&msg);
  d->ui.Destroy(true); d->client.Disconnect(); DestroyWindow(h); CoUninitialize();
  return int(msg.wParam);
}
