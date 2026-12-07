set -eo pipefail
cd "$(dirname "$0")"
AJ=/usr/lib/android-sdk/platforms/android-23/android.jar
BT=/usr/lib/android-sdk/build-tools/debian
rm -rf out && mkdir -p out/classes out/assets
cp -r ../www out/assets/www
javac -nowarn -source 8 -target 8 -bootclasspath $AJ -d out/classes src/it/gaurav/arcraiders/*.java
dalvik-exchange --dex --output=out/classes.dex out/classes
aapt package -f -M AndroidManifest.xml -S res -A out/assets -I $AJ -F out/app.unsigned.apk -0 arsc -0 jpg -0 png -0 woff2 --target-sdk-version 34
cd out && aapt add app.unsigned.apk classes.dex >/dev/null && cd ..
zipalign -f -p 4 out/app.unsigned.apk out/app.aligned.apk
[ -f ../keystore.jks ] || keytool -genkeypair -keystore ../keystore.jks -alias arc -keyalg RSA -keysize 2048 -validity 10000 -storepass arcraiders -keypass arcraiders -dname "CN=Arc Raiders DB" >/dev/null 2>&1
apksigner sign --ks ../keystore.jks --ks-pass pass:arcraiders --ks-key-alias arc --out out/ArcRaidersDB.apk out/app.aligned.apk
apksigner verify -v out/ArcRaidersDB.apk | head -5
ls -la out/ArcRaidersDB.apk
