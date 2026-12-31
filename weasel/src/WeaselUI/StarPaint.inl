extern "C" IMAGE_DOS_HEADER __ImageBase;
namespace {
constexpr UINT_PTR kStarTimer = 0x535443;
const BYTE* StarAtlas() {
  static const BYTE* data = []() -> const BYTE* {
    auto mod = reinterpret_cast<HMODULE>(&__ImageBase);
    auto res = FindResourceW(mod, MAKEINTRESOURCEW(8310), RT_RCDATA);
    if (!res || SizeofResource(mod, res) != 72 * 240 * 195 * 4) return nullptr;
    return static_cast<const BYTE*>(LockResource(LoadResource(mod, res)));
  }();
  return data;
}
bool StarPaint(ID2D1DeviceContext* dc, CRect r, float dpi) {
  const BYTE* atlas = StarAtlas();
  if (!atlas || r.IsRectEmpty()) return false;
  const auto frame = GetTickCount64() * 30 / 1000 % 72;
  ComPtr<ID2D1Bitmap> bmp;
  auto props = D2D1::BitmapProperties(D2D1::PixelFormat(
      DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED));
  if (FAILED(dc->CreateBitmap(D2D1::SizeU(240,195),atlas+frame*240*195*4,
                               960,props,&bmp))) return false;
  ComPtr<ID2D1SolidColorBrush> brush;
  if (FAILED(dc->CreateSolidColorBrush(D2D1::ColorF(0xfff4f5),&brush))) return false;
  float l = r.left, t = r.top, b = r.bottom, x = r.right;
  float scale = (b-t)/103.f;
  if (scale > .62f*dpi) scale = .62f*dpi;
  const float center = (t+b)*.5f;
  const float half = 51.5f*scale;
  auto fill = [&](float a,float y,float c,float z,UINT32 color) {
    brush->SetColor(D2D1::ColorF(color));
    dc->FillRectangle(D2D1::RectF(a,y,c,z),brush.Get());
  };
  fill(l-2,t,x+2,b,0xfff4f5);
  for (int j=0;j<2;++j) {
    float y = j ? b-3*dpi : t;
    fill(l-2,y,x+2,y+3*dpi,0x665298);
    for (int i=0;i<64;++i) {
      float glow=.5f+.5f*cosf(6.283185f*(i/64.f-frame/72.f));
      brush->SetColor(D2D1::ColorF(.58f+.38f*glow,.52f+.12f*glow,.94f));
      dc->FillRectangle(D2D1::RectF(l+(x-l)*i/64,y+dpi*.6f,
                         l+(x-l)*(i+1)/64+.5f,y+2.6f*dpi),brush.Get());
    }
  }
  if (center-half > t+1) {
    fill(l-3*dpi,t,l+1,center-half+1,0x695290);
    fill(l-3*dpi,center+half-1,l+1,b,0x695290);
    fill(x-1,t,x+3*dpi,center-half+1,0x695290);
    fill(x-1,center+half-1,x+3*dpi,b,0x695290);
  }
  auto draw = [&](float dx,float dy,float w,float h,float sx) {
    dc->DrawBitmap(bmp.Get(),D2D1::RectF(dx,dy,dx+w*scale,dy+h*scale),1.f,
      D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC,
      D2D1::RectF(sx,0,sx+w*.75f,h*.75f));
  };
  draw(l-162*scale,center-100*scale,164,200,0);
  draw(x-2*scale,center-100.5f*scale,156,260,123);
  return true;
}
}
