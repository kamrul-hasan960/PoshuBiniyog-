# Poshu Biniyog — Clean Source Package

এই প্যাকেজে API, Model এবং Blazor Web—তিনটি Project রাখা হয়েছে। Visual Studio-তে `PoshuBiniyog.slnx` খুলে কাজ শুরু করা যাবে।

## 1. প্রয়োজনীয় সফটওয়্যার

- Visual Studio 2022-এর .NET 10 support-সহ আপডেটেড সংস্করণ
- .NET 10 SDK
- SQL Server Express (`.\SQLEXPRESS`)
- SQL Server Management Studio (SSMS)

## 2. Existing Database Connection

API configuration:

`PoshuBiniyog.Api/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=PoshuBiniyogDB;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "InitializeDatabase": false,
  "PromptForAdmin": false
}
```

এই সেটিংস `PoshuBiniyogDB`-তে connect করার জন্য। নতুন Database তৈরি বা স্বয়ংক্রিয় Migration চালু করা হয়নি। Database-এর schema এই source-এর EF model-এর সঙ্গে না মিললে runtime error হতে পারে। সে ক্ষেত্রে backup ও schema comparison ছাড়া migration চালাবেন না।

Web API base URL:

`PoshuBiniyog/appsettings.json`

```json
{
  "ApiSettings": {
    "BaseUrl": "http://localhost:5181/"
  }
}
```

## 3. Visual Studio-তে Run

1. ZIP Extract করুন।
2. `PoshuBiniyog.slnx` খুলুন।
3. Solution Startup Profile-এ `New Profile` নির্বাচন করুন।
4. API এবং Web—দুটিই Start হবে; Model project আলাদা করে চালাতে হবে না।
5. Build > Rebuild Solution করুন।
6. F5 চাপুন।

Local URL:

- Web: `https://localhost:7190/` অথবা `http://localhost:5182/`
- API health: `http://localhost:5181/ready`

## 4. Device Image Upload

ছবি Device থেকে নির্বাচন করে Upload করা যাবে। সমর্থিত Format: JPG, PNG, WEBP; সর্বোচ্চ 5 MB।

API Project-এর `App_Data/uploads/`-এ ছবি রাখা হবে:

- `animals/`
- `receipts/`
- `health-reports/`
- `death-evidence/`

ছবির path SQL Server-এর বিদ্যমান ImagePath/ReceiptImagePath/ReportImagePath/EvidenceImagePath কলামে থাকবে। ছবির Binary SQL Server-এ রাখা হয় না।

Private image একই Web origin-এর `/media/...` endpoint দিয়ে দেখানো হয়; API query filter দিয়ে record ownership যাচাই করে। App_Data/uploads folder-এর নিয়মিত backup রাখুন। Publish করার সময় এই folder-এ application-এর write permission নিশ্চিত করতে হবে।

## 5. Existing Accounts

- Existing User rows ও password hashes পরিবর্তন করার কোনো seed/reset action রাখা হয়নি।
- `InitializeDatabase` false; app startup-এ Migration বা Database reset চালায় না।
- Existing Administrator account থাকলে সেটিই ব্যবহার করুন। নতুন Administrator স্বয়ংক্রিয়ভাবে তৈরি হবে না।

## 6. Google Login

Google OAuth এই package-এ implement করা হয়নি। Email/password login অপরিবর্তিত রাখা হয়েছে। Google OAuth setup-এর নির্দেশনা `GOOGLE_AUTH_SETUP_BN.md` ফাইলে দেওয়া হবে/আলাদা ধাপে সম্পন্ন হবে। Google Client Secret source code বা appsettings-এ commit করবেন না; User Secrets বা environment variable ব্যবহার করবেন।

## 7. গুরুত্বপূর্ণ সীমাবদ্ধতা

- এই package-এর source static review করা হয়েছে; এই execution environment-এ .NET SDK বা আপনার local SQL Server নেই। তাই এখানে `dotnet build` বা আপনার SSMS connection বাস্তবে চালিয়ে যাচাই করা সম্ভব হয়নি।
- Existing Database-এর schema এবং `__EFMigrationsHistory` না দেখে কোনো migration apply করবেন না।
- Refund creation বর্তমানে Administrator workflow-নির্ভর; Investor self-service refund request UI আলাদা করে সম্পূর্ণ করতে হবে।
- Registration duplicate email application-level check করে; existing database-এ unique email index আছে কি না আগে যাচাই করতে হবে।
- Uploaded file replace/remove করলে পুরোনো orphan file স্বয়ংক্রিয়ভাবে পরিষ্কার করার retention job এখনও নেই।
