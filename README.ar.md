# Re4QuadRemake

[English](README.md) | **العربية** | [Português (Brasil)](README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-2.0.1-red?style=flat-square)](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest)
![Status](https://img.shields.io/badge/Status-Active-success?style=flat-square)
[![Downloads](https://img.shields.io/github/downloads/YEMENI-modder/Re4QuadRemake/total.svg?cacheSeconds=0)](https://github.com/YEMENI-modder/Re4QuadRemake/releases)

<div dir="rtl">

**محرر غرف 3D للعبة Resident Evil 4 Ultimate HD Edition، من YEMENI و Player7z.**

![Re4QuadRemake](screenshot.jpg)

# عن البرنامج

برنامج **Re4QuadRemake** مبني على [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor) من **[@JADERLINK](https://github.com/JADERLINK)**، والأصلي توقف تطويره.

يضيف ويعدل الأعداء والعناصر والأحداث والكاميرات والإضاءة والتأثيرات وغيرها داخل الغرفة، بعرض 3D يبين كثير منها مثل اللعبة. الهدف **مو استبدال المشروع الأصلي**، الهدف توسيعه وتحديثه مع بقائه مألوف للي متعود عليه.

---

# التحميل

1. حمل `Re4QuadRemake.zip` من [آخر إصدار](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest).
2. **فك الملف المضغوط كامل** في مجلد عادي (مو `Program Files`).
3. شغل `Re4QuadRemake.exe`، ونافذة الترحيب تساعدك تختار اللغة والثيم ومجلد اللعبة.

### الأنظمة المدعومة

- Windows 10 و 11 (.NET Framework 4.8)
- Winlator (مع Wine-Mono)
- Linux / Wine (مع Wine-Mono)

---

# الملفات المدعومة

| النوع | الصيغ |
|---|---|
| الأعداء والأشياء والعناصر والأحداث | ESL (وأيضاً ESL.LFS), ETS, ITA, AEV |
| الأقفال، حذف العناصر | AVL, OSD |
| الرسائل | MDT |
| الكاميرات، مسارات الأعداء | CAM, RTP |
| الإضاءة، التأثيرات، حركات SMD | LIT, SAR, EFF, EAR, ANM |
| الأصوات | DSE, ESE, FSE |
| التصادم، مناطق البلوك | SAT, EAT, BLK |
| أغراض الغرفة، نقاط التفاعل | SMX, SHD, EMI |
| الملفات المضغوطة | UDAS, LFS |
| المشاريع | `.re4qrp` |

بعضها يحتاج مود أو باتش في اللعبة عشان يشتغل. ملفات AVL تحتاج DLL حق Qingsheng، و ANM تابع لنظام الحركات من Player7z.

---

# أهم الاختصارات

| المفتاح | الوظيفة |
|---|---|
| `F3` | اختيار الغرفة |
| `Ctrl + S` | حفظ الكل |
| `Ctrl + Z` / `Ctrl + Shift + Z` | تراجع / إعادة |
| `Ctrl + A` | إضافة شيء جديد |
| `Ctrl + D` | تكرار |
| `G` / `R` / `V` | تحريك / تدوير / تحجيم |
| `T` | نقل الشيء إلى الكاميرا |
| `Ctrl + E` | النظر من الكاميرا المختارة |
| `Ctrl + Shift + E` | تشغيل الكاميرا المختارة |
| `Ctrl + P` | الأشياء الجاهزة (Presets) |
| `Ctrl + F` | البحث في الغرفة |
| `F4` | الخيارات |
| `F11` | تشغيل اللعبة |

تقدر تغير أغلبها من نافذة الاختصارات.

---

# اللعبة المدعومة

- **Resident Evil 4 Ultimate HD Edition (2014)**

بعض الصيغ (ITA و ETS و AEV) تفتح ملفات نسخة 2007 أيضاً، لكن المشروع مصمم لنسخة UHD.

---

# ملاحظات

- المشروع قيد التطوير. **احتفظ بنسخة احتياطية من ملفاتك.**
- الواجهة **بالإنجليزي** و**العربي** و**البرتغالي البرازيلي**. أسماء الأعداء والعناصر والأشياء تبقى بالإنجليزي.
- لقيت مشكلة؟ افتح [Issue](https://github.com/YEMENI-modder/Re4QuadRemake/issues). أحدث ملف في مجلد `LOG\Crashes` بجنب البرنامج يفيدنا كثير.

---

# البناء من السورس

النسخة اللي تحملها جاهزة. ابنه بنفسك فقط إذا تبي تعدل الكود.

### من GitHub (بدون تثبيت أي شي)

1. سو **Fork** للريبو.
2. افتح تبويب **Actions** في نسختك وفعل الـ workflows.
3. اختر **Build EXE** ثم **Run workflow**. ويشتغل لحاله مع كل رفع على `main` أو `master`.
4. لما يخلص، افتح صفحة التشغيل وحمل **Re4QuadRemake** من قسم **Artifacts** في آخر الصفحة. هذا هو `Re4QuadRemake.zip` الجاهز.

### على ويندوز

1. ثبت [Build Tools for Visual Studio](https://visualstudio.microsoft.com/downloads/) (أو Visual Studio) مع **.NET desktop build tools** و **.NET Framework 4.8 targeting pack**.
2. حمل السورس وفك ضغطه.
3. افتح مجلد `Re4QuadRemake` واضغط مرتين على **`Build.bat`**. يسوي نفس شغل الـ workflow، ويحمل NuGet والمكتبات لوحده.

### على لينكس

```bash
sudo apt install mono-complete curl unzip zip
cd Re4QuadRemake
bash build.sh
```

البرنامج الناتج يشتغل على ويندوز و Wine و Winlator، مو على لينكس مباشرة.

ملف `Build.bat` و `build.sh` موجودين في مجلد `Re4QuadRemake` جنب ملف الـ sln. يحطون البرنامج في `bin/Release` داخله، وملف الإصدار `Re4QuadRemake.zip` جنبهم.

ملف [AGENTS.md](AGENTS.md) يشرح الكود، لك أو للذكاء الاصطناعي حقك.

---

# شكر وتقدير

### التطوير

- **[YEMENI](https://github.com/YEMENI-modder)**: صاحب المشروع والمسؤول عنه.
- **[Player7z](https://github.com/Player7z)**: مطور مشارك ومختبر، وصاحب إضافات AEV و ITA و CAM و ANM اللي يدعمها البرنامج.

### مبني على

- **[@JADERLINK](https://github.com/JADERLINK)**: [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor), أساس هذا البرنامج، و [Re4QuadNewAge](https://github.com/JADERLINK/Re4QuadNewAge)، وأدوات BIN و TPL و SMD و UDAS و EFF و ITM و ETM. وجزء من النصوص البرازيلية من ترجمته.
- **JADERLINK feat. Renzk**: [RE4QuadUltimateEditor](https://github.com/JADERLINK/RE4QuadUltimateEditor).
- **Rxuf**: [Re4QuadNewAge-Modded](https://github.com/Nawafxxxr/Re4QuadNewAge-Modded). أجزاء كبيرة جت منه، مثل RTP و CAM.
- **David Benepe (DavidSM64)**: [Quad64](https://github.com/DavidSM64/Quad64), المحرر اللي بدأ منه أول Quad.

### شكر خاص

- **[@r3nzk](https://github.com/r3nzk)**: [Re4QuadX](https://github.com/r3nzk/Re4QuadX), ألهمنا الـ Gizmo وعدة أفكار.
- **[@mualzahrani-wq](https://github.com/mualzahrani-wq)**: [الوضع الداكن](https://github.com/mualzahrani-wq/Re4QuadExtremeEditor) اللي ألهم الموجود هنا.
- **Mr.Curious** و **Son of Persia**: شروحات وأدوات وأبحاث عن صيغ الملفات.
- **[emoose](https://github.com/emoose/re4-research)**: أبحاث عن اللعبة و LFS و re4mdt. و **Thief1987** و **Zatarita**: صيغة نصوص MDT وأكوادها.
- **[Lordvinc](https://github.com/Lordvinc)**: ترجمة المحرر الأصلي إلى الإنجليزية.
- **Cedric Guillemet**: [ImGuizmo](https://github.com/CedricGuillemet/ImGuizmo), شكل وإحساس الـ Gizmo.

### المختبرين

Player7z, rekoodai, Wizx, AWK (Ayman), L7N, Botato, Kaiyo, Omar, Willow, Samer, وغيرهم كثير.

القائمة الكاملة مع المكتبات والخطوط ورخصها موجودة داخل البرنامج (`F1`) وفي مجلد `Licenses`.

### التطوير بالذكاء الاصطناعي

تقريباً **98%** من الكود مكتوب بالذكاء الاصطناعي: **Claude Sonnet 5 إلى 5.6** و **Claude Opus 5.6**، و **Codex** لأجزاء Player7z.

الأفكار والقرارات والاختبار داخل اللعبة والدمج من **YEMENI** و **Player7z**.

---

# الرخصة

هذا المشروع تحت رخصة **MIT**. التفاصيل في ملف [LICENSE](LICENSE).

</div>
