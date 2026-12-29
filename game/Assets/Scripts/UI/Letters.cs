using UnityEngine;
#if PREVIEW
using Painter2D = Preview.Svg; using Preview;
#else
using UnityEngine.UIElements;
#endif

namespace Bttb
{
    /// <summary>The name of the game in hand-drawn letters: each letter of "Bigger" is bigger than the one before it. The outlines are Caprasimo's (OFL), bent and painted here.</summary>
    public static class Letters
    {
        static string Glyph(char c, out float w)
        {
            switch (c)
            {
                case 'B': w = 717; return "M711 162Q711 112 689 81Q667 49 631 31Q595 14 553 7Q511 0 471 0L88 0Q62 0 46 13Q30 25 30 53Q30 78 40 90Q50 103 63 110Q76 118 86 129Q96 139 96 160L96 516Q96 538 86 548Q76 558 63 566Q50 573 40 585Q30 598 30 623Q30 650 46 663Q62 676 88 676L386 676Q434 676 485 666Q535 655 578 632Q621 608 648 569Q674 530 674 473Q674 410 636 374Q598 338 545 322Q587 313 625 293Q663 273 687 241Q711 209 711 162ZM339 578L336 578L336 345L354 345Q409 345 430 376Q451 408 451 458Q451 513 423 545Q396 578 339 578ZM476 172Q476 211 453 237Q430 263 390 263L336 263L336 179Q336 142 354 120Q373 98 411 98Q447 98 461 119Q476 140 476 172Z";
                case 'i': w = 356; return "M251 516Q271 516 282 502Q293 488 293 469L293 147Q293 133 294 119Q295 105 305 95Q318 82 326 74Q335 66 335 44Q335 23 322 11Q308 0 287 0L80 0Q59 0 45 11Q32 22 32 44Q32 65 40 74Q48 83 62 95Q71 105 73 120Q74 134 74 147L74 317Q74 327 72 338Q71 348 64 355Q62 358 59 359Q57 361 55 363Q44 374 35 381Q26 388 26 406Q26 426 38 437Q50 447 67 454L172 496Q191 503 211 510Q231 516 251 516ZM178 518Q146 518 115 527Q83 536 62 558Q41 580 41 617Q41 654 62 675Q83 696 115 705Q147 714 178 714Q208 714 240 705Q272 696 294 675Q316 654 316 617Q316 579 294 557Q273 536 241 527Q209 518 178 518Z";
                case 'g': w = 578; return "M590 -39Q590 -80 564 -107Q539 -135 499 -152Q458 -169 412 -178Q366 -187 323 -190Q281 -193 252 -193Q232 -193 202 -192Q172 -190 140 -186Q107 -181 78 -170Q50 -160 32 -141Q14 -123 14 -94Q14 -59 41 -39Q68 -20 107 -10Q89 -3 78 10Q66 23 66 45Q66 74 85 92Q104 109 133 118Q162 127 192 131Q148 142 111 163Q73 184 50 219Q26 254 26 306Q26 361 48 400Q70 439 106 463Q143 487 189 499Q234 511 282 513Q297 553 319 593Q340 633 373 660Q406 687 455 687Q495 687 521 663Q547 640 547 599Q547 565 531 538Q514 511 477 511Q450 511 436 525Q422 538 412 552Q401 565 387 565Q372 565 361 547Q351 528 344 511Q396 504 443 483Q490 461 520 421Q549 382 549 322Q549 269 528 230Q506 192 469 167Q433 143 388 132Q343 120 296 120Q281 120 266 121Q260 115 260 109Q260 100 275 95Q289 91 309 90Q329 89 347 90Q365 90 372 90Q407 90 445 87Q483 84 516 72Q549 60 569 33Q590 7 590 -39ZM274 438Q260 438 254 426Q248 415 247 399Q246 384 246 375Q246 361 247 332Q249 303 254 271Q260 240 271 218Q282 195 301 195Q316 195 322 206Q329 217 330 232Q331 247 331 257Q331 271 330 301Q328 331 323 362Q318 394 306 416Q294 438 274 438ZM189 -55Q189 -70 204 -79Q219 -88 240 -92Q261 -97 281 -98Q300 -99 310 -99Q320 -99 342 -96Q364 -93 382 -84Q401 -76 401 -61Q401 -39 383 -30Q364 -21 341 -20Q318 -18 303 -18Q281 -18 258 -19Q236 -20 213 -21Q203 -28 196 -37Q189 -45 189 -55Z";
                case 'e': w = 530; return "M511 323Q511 279 486 257Q460 234 418 234L221 234Q232 192 261 164Q290 135 344 135Q366 135 387 144Q408 153 427 166Q446 178 460 187Q474 196 481 196Q496 196 502 186Q508 176 508 163Q508 119 488 85Q467 52 433 30Q399 8 359 -3Q318 -14 279 -14Q203 -14 144 18Q85 49 52 107Q20 164 20 242Q20 325 52 386Q83 448 144 482Q204 516 288 516Q346 516 397 494Q448 472 479 429Q511 386 511 323ZM212 310Q212 304 212 299L263 299Q282 299 289 307Q295 316 295 333Q295 345 292 364Q290 383 281 398Q272 414 256 414Q242 414 233 402Q224 390 220 372Q215 354 214 337Q212 320 212 310Z";
                case 'r': w = 535; return "M290 290L290 147Q290 119 296 109Q303 99 331 93Q356 88 371 82Q386 75 386 44Q386 22 373 11Q359 0 338 0L80 0Q59 0 45 11Q32 22 32 44Q32 62 38 71Q45 80 53 87Q62 94 69 105Q75 117 75 140L75 317Q75 339 68 350Q60 361 51 368Q41 374 33 382Q26 390 26 406Q26 425 38 436Q51 447 67 454L189 502Q201 507 213 511Q225 516 238 516Q255 516 264 503Q272 490 275 473Q278 456 280 443Q281 435 283 426Q284 417 285 408Q300 453 332 484Q363 516 419 516Q458 516 481 496Q504 477 514 446Q523 416 523 381Q523 350 515 320Q507 291 486 271Q465 252 428 252Q387 252 368 265Q349 278 344 296Q338 315 338 333Q338 352 335 365Q332 377 317 377Q304 377 298 359Q292 341 291 320Q290 299 290 290Z";
                case 't': w = 463; return "M250 -14Q167 -14 118 25Q70 63 70 151L70 364Q70 385 61 395Q52 405 40 412Q27 418 18 428Q9 438 9 457Q9 477 23 489Q37 500 56 500L78 500Q92 500 106 514Q120 529 135 550Q149 572 165 593Q181 614 199 629Q217 643 238 643Q263 643 276 629Q290 616 290 591L290 500L401 500Q419 500 433 491Q446 482 446 462Q446 435 428 420Q411 406 387 402Q362 397 341 397L290 397L290 204Q290 180 299 158Q309 137 337 137Q356 137 370 148Q383 159 395 170Q407 181 421 181Q434 181 439 168Q444 156 444 146Q444 97 414 61Q384 25 340 5Q295 -14 250 -14Z";
                case 'h': w = 679; return "M251 734Q271 734 282 720Q293 707 293 688L293 424Q332 459 379 488Q425 516 472 516Q520 516 552 492Q583 469 600 432Q616 394 616 350L616 147Q616 130 617 121Q618 111 623 104Q628 96 640 83Q649 72 653 66Q657 60 657 44Q657 23 644 11Q631 0 610 0L404 0Q383 0 372 12Q361 24 361 44Q361 63 370 73Q378 83 387 94Q396 106 396 130L396 297Q396 321 386 343Q377 364 348 364Q331 364 317 358Q304 351 293 341L293 134Q293 112 298 100Q304 89 311 82Q318 75 323 67Q329 60 329 44Q329 24 317 12Q306 0 286 0L80 0Q59 0 45 11Q32 22 32 44Q32 61 38 70Q44 79 52 86Q61 93 67 104Q73 116 73 137L73 537Q73 559 66 570Q59 581 50 587Q40 593 33 601Q26 609 26 625Q26 644 39 655Q51 666 67 672L173 715Q192 722 211 728Q231 734 251 734Z";
                case 'a': w = 567; return "M20 112Q20 157 41 187Q62 217 95 236Q129 254 169 262Q208 270 245 270Q256 270 267 269Q278 269 289 267L289 394Q289 406 284 422Q279 438 263 438Q248 438 244 426Q241 414 241 402Q241 397 241 392Q241 387 241 382Q241 332 207 311Q172 291 127 291Q90 291 63 308Q36 324 36 366Q36 383 42 398Q49 414 59 426Q89 462 134 481Q179 500 229 508Q279 515 323 515Q373 515 415 500Q456 486 481 453Q506 420 506 365L506 140Q506 131 510 125Q514 119 523 119Q530 119 535 123Q541 128 548 128Q562 128 569 118Q576 108 576 95Q576 61 555 36Q535 12 504 -1Q473 -14 442 -14Q405 -14 368 2Q331 18 316 52Q292 18 248 2Q205 -14 164 -14Q125 -14 93 0Q60 15 40 43Q20 71 20 112ZM240 155Q240 136 249 118Q258 101 281 101Q285 101 289 102L289 203Q281 207 272 207Q253 207 247 188Q240 170 240 155Z";
                case 'n': w = 671; return "M250 516Q270 516 281 502Q291 488 291 469L291 424Q330 460 376 488Q422 516 468 516Q515 516 546 492Q578 469 594 431Q609 394 609 350L609 147Q609 133 611 120Q612 107 621 95Q632 81 641 73Q649 65 649 44Q649 23 636 11Q623 0 602 0L398 0Q377 0 366 12Q355 24 355 44Q355 63 364 73Q373 84 381 95Q390 107 390 128L390 297Q390 320 381 342Q372 364 343 364Q326 364 314 358Q302 351 291 341L291 141Q291 128 292 115Q293 101 302 90Q312 78 319 70Q326 62 326 44Q326 24 315 12Q304 0 283 0L79 0Q58 0 45 11Q32 23 32 44Q32 61 38 70Q44 79 52 86Q60 94 66 105Q72 117 72 136L72 317Q72 339 65 351Q58 362 49 368Q40 375 33 383Q26 391 26 406Q26 425 39 436Q51 447 67 454L172 496Q191 504 210 510Q229 516 250 516Z";
            }
            w = 300; return "";
        }
        static readonly float[] num = new float[4];
        /// <summary>Adds one letter to the current path. o: where its baseline starts; s: pixels per em; lean: slant; turn: degrees.</summary>
        static void Trace(Painter2D p, char c, Vector2 o, float s, float turn, Vector2 off)
        {
            string g = Glyph(c, out _); float sn = Mathf.Sin(turn * Mathf.Deg2Rad), cs = Mathf.Cos(turn * Mathf.Deg2Rad); s /= 1000; Vector2 V(float x, float y) { x *= s; y *= -s; return new Vector2(o.x + off.x + x * cs - y * sn, o.y + off.y + x * sn + y * cs); }
            Vector2 last = default; int i = 0; char op = 'M'; while (i < g.Length)
            {
                op = g[i++]; if (op == 'Z') { p.ClosePath(); continue; } int want = op == 'Q' ? 4 : 2; for (int k = 0; k < want; k++) { while (i < g.Length && g[i] == ' ') i++; bool neg = false; if (g[i] == '-') { neg = true; i++; } float v = 0; while (i < g.Length && g[i] >= '0' && g[i] <= '9') v = v * 10 + (g[i++] - '0'); num[k] = neg ? -v : v; }
                if (op == 'M') p.MoveTo(last = V(num[0], num[1])); else if (op == 'L') p.LineTo(last = V(num[0], num[1]));
                // Curves are cut into straight pieces here: Unity 7 strokes a curve that directly follows a MoveTo from the corner of the panel.
                else { Vector2 a = last, b = V(num[0], num[1]), e = V(num[2], num[3]); int n = Mathf.Clamp((int)(Mathf.Sqrt((b - a).magnitude + (e - b).magnitude) * .9f), 2, 12); for (int k = 1; k <= n; k++) { float t = k / (float)n, r = 1 - t; p.LineTo(a * (r * r) + b * (2 * r * t) + e * (t * t)); } last = e; }
            }
        }
        struct Put { public char C; public Vector2 At; public float S, Turn; public int Row; }
        static Vector2 lo, hi; static float ribA, ribB; static readonly Put[] puts = Lay();
        static Put[] Lay()
        {
            var l = new System.Collections.Generic.List<Put>(); float x = 0; string a = "Bigger"; for (int i = 0; i < a.Length; i++) { float k = i / 5f, s = Mathf.Lerp(.46f, 1.34f, Mathf.Pow(k, 1.12f)); Glyph(a[i], out float w); l.Add(new Put { C = a[i], S = s, At = new Vector2(x, .02f - .05f * Mathf.Sin(k * 3.1f)), Turn = i switch { 0 => -5, 1 => -3, 2 => 2, 3 => -2, 4 => 1.5f, _ => 3 }, Row = 0 }); x += w / 1000 * s * (i == 4 ? .97f : .985f); }
            float wide = x; x = wide * .30f; float y = .50f; ribA = x; foreach (char c in "than the") { if (c == ' ') { x += .10f; continue; } Glyph(c, out float w); l.Add(new Put { C = c, S = .30f, At = new Vector2(x, y - .02f * x), Turn = -2.4f, Row = 1 }); x += w / 1000 * .30f; }
            ribB = x; x = .02f; y = 1.40f; int n = 0; foreach (char c in "Barn") { Glyph(c, out float w); float s = 1.16f; l.Add(new Put { C = c, S = s, At = new Vector2(x, y + (n % 2 == 0 ? 0 : .012f)), Turn = n switch { 0 => -1.5f, 1 => 1.2f, 2 => -1f, _ => 1.5f }, Row = 2 }); x += w / 1000 * s * .985f; n++; }
            lo = new Vector2(-.05f, -.92f); hi = new Vector2(Mathf.Max(wide, x) + .06f, 1.56f); return l.ToArray();
        }
        /// <summary>Width over height of the whole title.</summary>
        public static float Aspect => (hi.x - lo.x) / (hi.y - lo.y);
        /// <summary>Draws the title to fill a box. in01: how far the letters have landed (they drop in one after the other).</summary>
        public static void Title(Painter2D p, float w, float h, float in01 = 1)
        {
            float u = Mathf.Min(w / (hi.x - lo.x), h / (hi.y - lo.y)); Vector2 o = new Vector2((w - (hi.x - lo.x) * u) / 2, (h - (hi.y - lo.y) * u) / 2) - lo * u; int n = puts.Length;
            Vector2 At(in Put q, int i, out float s, out bool on) { float k = Mathf.Clamp01(in01 * (n + 5) / 6f - i / 6f); on = k > 0; float b = 1 + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2); s = q.S * u * Mathf.Max(.01f, b); return o + q.At * u + new Vector2((q.S * u - s) * .3f, 0); }
            // "than the" sits on a strip of torn paper, under the big letters
            if (in01 > .3f) { float a = Mathf.Clamp01((in01 - .3f) * 6); var c = o + new Vector2((ribA + ribB) / 2, .385f) * u; float rw = (ribB - ribA + .46f) * u * a, rh = .38f * u; Ribbon(p, c, rw, rh, -1.3f); }
            // behind everything a soft dark outline, so it reads over sky and roofs alike
            for (int pass = 0; pass < 4; pass++) for (int i = 0; i < n; i++)
            {
                var q = puts[i]; if (q.Row == 1) { if (pass != 2) continue; var a1 = At(q, i, out float s1, out bool on1); if (!on1) continue; p.fillColor = Art.Ink; p.BeginPath(); Trace(p, q.C, a1, s1, q.Turn, default); p.Fill(); continue; }
                var at = At(q, i, out float s, out bool on); if (!on) continue; float d = s * .012f;
                if (pass == 0) { p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = new Color(.09f, .045f, .03f, .30f); p.lineWidth = s * .13f; p.BeginPath(); Trace(p, q.C, at, s, q.Turn, new Vector2(d * 1.5f, d * 6f)); p.Stroke(); }
                else if (pass == 1) { for (int e = 6; e >= 0; e--) { p.strokeColor = p.fillColor = e > 3 ? Art.Char : Art.Burnt; p.lineWidth = s * (e > 3 ? .062f : .05f); p.BeginPath(); Trace(p, q.C, at, s, q.Turn, new Vector2(d * .55f, d) * e); if (e is 0 or 3 or 6) p.Stroke(); p.Fill(); } p.strokeColor = Art.Char; p.lineWidth = s * .058f; p.BeginPath(); Trace(p, q.C, at, s, q.Turn, default); p.Stroke(); }
                else if (pass == 2)
                {
                    // carved wood: a light edge above, the painted face, and a shade that comes up from below
                    p.fillColor = new Color(1, .97f, .86f); p.BeginPath(); Trace(p, q.C, at, s, q.Turn, default); p.Fill();
                    float up = q.Row == 0 ? .74f : .72f; Art.Fade(p, new Color(1f, .90f, .62f), q.Row == 0 ? new Color(.90f, .47f, .16f) : new Color(.80f, .30f, .13f), at - new Vector2(0, s * up), at + new Vector2(0, s * (q.C == 'g' ? .19f : .02f))); p.BeginPath(); Trace(p, q.C, at, s * .994f, q.Turn, new Vector2(s * .003f, s * .013f)); p.Fill(); Art.NoFade(p, Art.Ink);
                }
                else { p.strokeColor = new Color(.24f, .10f, .05f, .55f); p.lineWidth = Mathf.Max(.6f, s * .008f); p.BeginPath(); Trace(p, q.C, at, s, q.Turn, default); p.Stroke(); }
            }
            // and somebody small sits on the smallest letter
            if (in01 > .75f) { var b = puts[0]; Art.Dragon(p, o + (b.At + new Vector2(.20f, -.345f)) * u, u * .46f * Mathf.Clamp01((in01 - .75f) * 5), Art.Skin.First, false); }
        }
        static void Ribbon(Painter2D p, Vector2 c, float w, float h, float deg)
        {
            if (w < 2) return; float sn = Mathf.Sin(deg * Mathf.Deg2Rad), cs = Mathf.Cos(deg * Mathf.Deg2Rad); Vector2 V(float x, float y) => c + new Vector2(x * cs - y * sn, x * sn + y * cs); float a = w / 2, b = h / 2, t = h * .34f;
            void Shape(float g, float dx, float dy) { p.BeginPath(); Art.From(p, V(-a - g + dx, -b - g + dy)); p.QuadraticCurveTo(V(dx, -b - g + dy - h * .10f), V(a + g + dx, -b - g + dy)); p.LineTo(V(a - t + dx + g * .3f, dy)); p.LineTo(V(a + g + dx, b + g + dy)); p.QuadraticCurveTo(V(dx, b + g + dy - h * .10f), V(-a - g + dx, b + g + dy)); p.LineTo(V(-a + t + dx - g * .3f, dy)); p.ClosePath(); }
            p.fillColor = new Color(.08f, .04f, .02f, .4f); Shape(h * .06f, h * .03f, h * .10f); p.Fill(); p.fillColor = Art.Char; Shape(h * .055f, 0, 0); p.Fill(); p.fillColor = Art.Burnt; Shape(h * .025f, 0, 0); p.Fill(); p.fillColor = Art.Paper; Shape(0, 0, 0); p.Fill(); p.strokeColor = new Color(.45f, .26f, .12f, .35f); p.lineWidth = h * .025f; Shape(-h * .09f, 0, 0); p.Stroke();
        }
    }
}
