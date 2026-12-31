#pragma once
#include <WeaselUI.h>
inline void StarStyle(weasel::UIStyle& s) {
  using S = weasel::UIStyle;
  s.layout_type = S::LAYOUT_HORIZONTAL;
  s.align_type = S::ALIGN_CENTER;
  s.margin_x = 12; s.margin_y = 10; s.spacing = 4;
  s.min_width = s.min_height = 0; s.max_width = 760;
  s.hilite_padding_x = 5; s.hilite_padding_y = 3;
  s.hilite_spacing = 3; s.candidate_spacing = 15;
  s.round_corner = 6; s.round_corner_ex = 10;
  s.border = 0; s.shadow_radius = 0;
  s.shadow_color = s.hilited_shadow_color = s.candidate_shadow_color = 0;
  s.hilited_candidate_shadow_color = s.hilited_mark_color = 0;
  s.candidate_back_color = s.hilited_back_color = 0;
  s.candidate_border_color = s.hilited_candidate_border_color = 0;
  s.back_color = 0xfff5f4ff;
  s.text_color = s.hilited_text_color = 0xff593354;
  s.candidate_text_color = 0xff804660;
  s.label_text_color = s.comment_text_color = 0xff986f90;
  s.hilited_candidate_back_color = 0xffeadeff;
  s.hilited_candidate_text_color = s.hilited_label_text_color = 0xff7524ad;
  s.hilited_comment_text_color = 0xff894797;
  s.label_text_format = L"%s";
  s.font_face = s.label_font_face = s.comment_font_face = L"Microsoft YaHei UI";
  s.font_point = 12; s.label_font_point = s.comment_font_point = 10;
}
