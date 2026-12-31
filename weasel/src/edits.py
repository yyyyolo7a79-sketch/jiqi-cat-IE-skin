from pathlib import Path
def sub(file,a,b):
 p=Path(file)
 s=p.read_text(encoding='utf8')
 assert a in s
 p.write_text(s.replace(a,b,1),encoding='utf8',newline='\n')
c='WeaselTSF/CandidateList.cpp'
sub(c,'#include "WeaselTSF.h"','#include "WeaselTSF.h"\n#include <StarStyle.h>')
sub(c,'_ui->style() = sty;','_ui->style() = sty;\n  StarStyle(_ui->style());')
sub(c,'_ui->style() = _style;','_ui->style() = _style;\n    StarStyle(_ui->style());')
p='WeaselUI/WeaselPanel.cpp'
sub(p,'#define DPI_SCALE','#include "StarPaint.inl"\n#define DPI_SCALE')
sub(p,'void WeaselPanel::_ClearTimers() {','void WeaselPanel::_ClearTimers() {\n  if (m_hWnd) ::KillTimer(m_hWnd, kStarTimer);')
sub(p,'  ::ShowWindow(m_hWnd, nCmdShow);','''  ::ShowWindow(m_hWnd, nCmdShow);
  if (nCmdShow == SW_HIDE || !m_candidateCount)
    ::KillTimer(m_hWnd, kStarTimer);
  else if (StarAtlas())
    ::SetTimer(m_hWnd, kStarTimer, 30, nullptr);''')
sub(p,'      IsToRoundStruct roundInfo;\n      _HighlightRect(rc,','''      if (!(m_candidateCount && m_style.layout_type == UIStyle::LAYOUT_HORIZONTAL &&
            StarPaint(m_pD2D->dc.Get(),rc,m_pD2D->m_dpiScaleLayout))) {
      IsToRoundStruct roundInfo;
      _HighlightRect(rc,''')
sub(p,'m_style.border_color, roundInfo);','m_style.border_color, roundInfo);\n      }')
sub(p,'  int y = m_inputPos.bottom;','''  int y = m_inputPos.bottom;
  if (m_candidateCount && StarAtlas() && m_style.layout_type == UIStyle::LAYOUT_HORIZONTAL) {
    x -= m_layout->offsetX;
    if (adj) y -= m_layout->offsetY;
  }''')
sub(p,'    case WM_TIMER:', '''    case WM_NCHITTEST:
      if (m_layout && m_candidateCount && StarAtlas()) {
        POINT pt{GET_X_LPARAM(lParam), GET_Y_LPARAM(lParam)};
        ScreenToClient(hwnd,&pt);
        if (!PtInRect(&m_layout->GetContentRect(),pt)) return HTTRANSPARENT;
      }
      break;
    case WM_TIMER:
      if (wParam == kStarTimer) {
        if (m_candidateCount && IsWindowVisible(hwnd) && !hide_candidates)
          DoPaint();
        return 0;
      }''')
sub('WeaselUI/HorizontalLayout.cpp','  int width = offsetX', '''  if (candidates_count && _pD2D && _style.back_color == 0xfff5f4ff) {
    offsetX = int(104 * _pD2D->m_dpiScaleLayout);
    offsetY = int(69 * _pD2D->m_dpiScaleLayout);
  }
  int width = offsetX''')
with open('WeaselTSF/WeaselTSF.rc','ab') as f:f.write(b'\r\n8310 RCDATA "starcat.bin"\r\n')
