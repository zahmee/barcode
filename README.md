<div dir="rtl">

# طباعة لواصق الباركود

[![البناء](https://github.com/zahmee/barcode/actions/workflows/ci.yml/badge.svg)](https://github.com/zahmee/barcode/actions/workflows/ci.yml)
[![الرخصة: MIT](https://img.shields.io/badge/License-MIT-2ea44f.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)

تطبيق سطح مكتب عربي ومفتوح المصدر لإدارة الأصناف وطباعة لواصق الباركود للصيدليات والمتاجر. يعمل محليًا على Windows، ويحفظ البيانات في SQLite، ويدعم الطابعات الحرارية والطابعات العادية.

<p align="center">
  <img src="main-form.png" alt="الشاشة الرئيسية لتطبيق طباعة لواصق الباركود" width="900">
</p>

## المزايا

- إدارة الأصناف والبحث الفوري والتعديل الجماعي لعدد اللواصق.
- طباعة `Code 128` و`EAN-13` و`QR Code` مع معاينة حية قبل الطباعة.
- قوالب لواصق قابلة للتخصيص بالمليمتر، مع دعم عدة لواصق في الصف والتدوير 180 درجة.
- استيراد من Excel وCSV أو من نص منسوخ مباشرة.
- استيراد للقراءة فقط من SQL Server وMySQL وMicrosoft Access.
- تصدير الأصناف إلى Excel وCSV.
- نسخ احتياطي محلي يومي لقاعدة البيانات.
- واجهة عربية واتجاه من اليمين إلى اليسار.

## المتطلبات

### لتشغيل نسخة منشورة

- Windows 10 أو Windows 11 بنواة 64 بت.
- لا تحتاج إلى تثبيت ‎.NET عند استخدام النسخة المنشورة ذاتيًا من صفحة [الإصدارات](https://github.com/zahmee/barcode/releases).

### للتطوير من المصدر

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- Visual Studio مع حزمة تطوير تطبيقات سطح المكتب بـ‎.NET، أو أي محرر يدعم مشاريع C# وWindows Forms (اختياري).

## التشغيل من المصدر

```powershell
git clone https://github.com/zahmee/barcode.git
cd barcode
dotnet restore
dotnet run --project src/BarcodeLabels
```

ينشئ التطبيق ملف `barcode.db` تلقائيًا بجانب الملف التنفيذي عند التشغيل الأول. هذا الملف محلي ومُستبعد من Git لأنه قد يحتوي على بيانات الأصناف والإعدادات ونص اتصال قاعدة البيانات الخارجية.

## إنشاء نسخة Windows مستقلة

```powershell
dotnet restore
dotnet publish src/BarcodeLabels/BarcodeLabels.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o artifacts/BarcodeLabels
```

الناتج يكون في `artifacts/BarcodeLabels`. عند دفع وسم إصدار مثل `v1.1.0`، ينشئ GitHub Actions ملف ZIP مستقلًا ويرفقه تلقائيًا بإصدار GitHub.

## الاستخدام السريع

1. أضف الأصناف يدويًا أو استوردها من Excel أو CSV.
2. اضبط اسم المتجر والعملة والطابعة الافتراضية من الإعدادات.
3. أنشئ قالبًا مطابقًا لمقاس اللاصق الفعلي.
4. أضف الأصناف إلى سلة الطباعة وحدد الكميات.
5. راجع المعاينة، ثم اطبع واختبر الباركود بقارئ فعلي.

> للطابعات الحرارية: استخدم التعريف الرسمي للطابعة، واضبط مقاس الورق في Windows ليطابق مقاس القالب داخل التطبيق.

## الاستيراد من قاعدة بيانات خارجية

الاتصال الخارجي مخصص للاستيراد بالقراءة فقط. استخدم حساب قاعدة بيانات محدود الصلاحيات ولا تمنحه صلاحيات تعديل أو حذف. إذا احتوى نص الاتصال على كلمة مرور فسيُحفظ داخل ملف `barcode.db` المحلي؛ لذلك احمِ الجهاز ولا تشارك قاعدة البيانات أو النسخ الاحتياطية علنًا.

## ملف تجريبي

يتوفر ملف [sample-items.csv](samples/sample-items.csv) لتجربة الاستيراد مباشرة.

## الفحص والبناء

```powershell
dotnet restore --locked-mode
dotnet build BarcodeLabels.sln -c Release --no-restore
dotnet run --project src/BarcodeLabels -c Release --no-build -- --testrender label.png
```

يفحص الأمر الأخير توليد وقراءة أنواع الباركود المدعومة، ويكتب النتيجة في `label.png.txt`. كما ينفّذ GitHub Actions البناء والفحص نفسه تلقائيًا لكل طلب سحب ولكل تحديث على الفرع `main`.

## بنية المشروع

```text
src/BarcodeLabels/       التطبيق ومكوناته
samples/                 ملفات بيانات تجريبية
.github/workflows/       فحص البناء وإنشاء الإصدارات
BarcodeLabels.sln        ملف الحل
```

## المساهمة

المساهمات والاقتراحات مرحب بها. اقرأ [دليل المساهمة](CONTRIBUTING.md) قبل فتح طلب سحب. للإبلاغ عن مشكلة أمنية، اتبع [سياسة الأمان](SECURITY.md) ولا تنشر البيانات الحساسة في Issue عامة.

## الرخصة

هذا المشروع متاح بموجب [رخصة MIT](LICENSE). يمكنك استخدامه ونسخه وتعديله وتوزيعه، بما في ذلك الاستخدام التجاري، مع الإبقاء على إشعار حقوق النشر والرخصة.

</div>

## English summary

Barcode Labels is an Arabic-first Windows desktop application for managing products and printing customizable Code 128, EAN-13, and QR labels. It is built with .NET 10, Windows Forms, and SQLite, and is released under the MIT License.
