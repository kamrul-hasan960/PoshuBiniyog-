# Poshu Biniyog — Google Login Setup (পরবর্তী ধাপ)

এই বর্তমান source package-এ Google OAuth code যোগ করা হয়নি। Email/password authentication আগের মতো থাকবে। Google OAuth implementation করার আগে নিচের Google Cloud configuration প্রস্তুত করা যাবে; তবে final callback URL code integration-এর সময় নির্ধারণ করতে হবে।

## Step 1 — Google Cloud Project

1. Google Cloud Console খুলুন: https://console.cloud.google.com/
2. নিজের account দিয়ে sign in করুন।
3. একটি নতুন project তৈরি করুন অথবা নির্দিষ্ট existing project নির্বাচন করুন।
4. Project name দিন, যেমন `PoshuBiniyog`।

## Step 2 — OAuth Consent Screen

1. Google Auth Platform / OAuth consent screen-এ যান।
2. App name: `Poshu Biniyog` দিন।
3. User support email নির্বাচন করুন।
4. Developer contact email দিন।
5. প্রয়োজনীয় basic profile ও email scope ছাড়া অতিরিক্ত scope যোগ করবেন না।
6. Testing mode-এ থাকলে Test Users হিসেবে নিজের Google account যোগ করুন।

## Step 3 — OAuth Client তৈরি

1. Google Auth Platform-এর Clients অংশে যান।
2. Create Client নির্বাচন করুন।
3. Application type: Web application নির্বাচন করুন।
4. Name দিন `PoshuBiniyog Web`।
5. Authorized JavaScript origins ও Authorized redirect URI এখনই অনুমান করে দেবেন না। OAuth callback route code integration-এর সময় নির্ধারণ করে সঠিক URI দেওয়া হবে।
6. Client ID এবং Client Secret তৈরি হলে নিরাপদ স্থানে রাখুন। Chat, screenshot বা source control-এ Secret পাঠাবেন না।

## Step 4 — যখন code integration শুরু হবে

- Google Client ID ও Secret User Secrets অথবা environment variables-এ রাখা হবে।
- Google email verified কি না যাচাই করা হবে।
- Existing email-এর account linking নিরাপদভাবে করা হবে; শুধু একই email claim দেখেই অন্ধভাবে account merge করা হবে না।
- নতুন Google account-কে Administrator role দেওয়া হবে না। নতুন account-এর role হবে নির্ধারিত registration policy অনুযায়ী।
- Google sign-in সফল হলে existing Web cookie এবং API ticket architecture-এর সঙ্গে compatible session তৈরি হবে।
- Role অনুযায়ী Admin, Investor বা FarmOwner dashboard-এ redirect হবে।

## Step 5 — Final callback URL

OAuth code implement করার পর local HTTPS callback URL এবং production callback URL এই ফাইলে সংযোজন করতে হবে। Google Console-এ redirect URI character-by-character exact match হতে হবে।
