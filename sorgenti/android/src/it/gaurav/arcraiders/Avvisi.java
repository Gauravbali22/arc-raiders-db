package it.gaurav.arcraiders;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;
import org.json.JSONArray;
import org.json.JSONObject;

/** Avvisi programmati degli eventi: AlarmManager + notifiche, salvati per il riavvio del telefono. */
public class Avvisi {
    static final String CANALE = "eventi";
    static final String PREF = "avvisi";
    static final int FLAG_IMMUTABLE = 0x04000000; // PendingIntent.FLAG_IMMUTABLE (API 23)
    static final int MAX = 60;

    static SharedPreferences prefs(Context c) { return c.getSharedPreferences(PREF, Context.MODE_PRIVATE); }

    /** Sostituisce tutti gli avvisi programmati con quelli della lista JSON [{at,title,body}]. */
    static void programma(Context c, String json) throws Exception {
        JSONArray in = new JSONArray(json);
        JSONArray keep = new JSONArray();
        long now = System.currentTimeMillis();
        for (int i = 0; i < in.length() && keep.length() < MAX; i++) {
            JSONObject o = in.getJSONObject(i);
            long at = o.optLong("at", 0);
            if (at > now + 5000) keep.put(new JSONObject().put("at", at).put("title", o.optString("title", "Arc Raiders")).put("body", o.optString("body", "")));
        }
        annullaTutti(c);
        prefs(c).edit().putString("lista", keep.toString()).apply();
        imposta(c, keep);
    }

    static void annullaTutti(Context c) {
        AlarmManager am = (AlarmManager) c.getSystemService(Context.ALARM_SERVICE);
        int n = prefs(c).getInt("n", MAX);
        for (int i = 0; i < Math.max(n, 0); i++) {
            PendingIntent pi = PendingIntent.getBroadcast(c, 1000 + i, new Intent(c, AvvisiReceiver.class).setAction(AvvisiReceiver.AZIONE), PendingIntent.FLAG_NO_CREATE | FLAG_IMMUTABLE);
            if (pi != null) { am.cancel(pi); pi.cancel(); }
        }
        prefs(c).edit().putInt("n", 0).apply();
    }

    static void imposta(Context c, JSONArray lista) {
        AlarmManager am = (AlarmManager) c.getSystemService(Context.ALARM_SERVICE);
        long now = System.currentTimeMillis();
        int n = 0;
        for (int i = 0; i < lista.length(); i++) {
            JSONObject o = lista.optJSONObject(i);
            if (o == null || o.optLong("at") <= now) continue;
            Intent it = new Intent(c, AvvisiReceiver.class).setAction(AvvisiReceiver.AZIONE)
                .putExtra("title", o.optString("title")).putExtra("body", o.optString("body")).putExtra("id", 2000 + n);
            PendingIntent pi = PendingIntent.getBroadcast(c, 1000 + n, it, PendingIntent.FLAG_UPDATE_CURRENT | FLAG_IMMUTABLE);
            long at = o.optLong("at");
            try { am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, pi); }
            catch (SecurityException e) { am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, pi); }
            n++;
        }
        prefs(c).edit().putInt("n", n).apply();
    }

    /** Dopo il riavvio: rimette gli avvisi ancora nel futuro. */
    static void ripristina(Context c) {
        try { imposta(c, new JSONArray(prefs(c).getString("lista", "[]"))); } catch (Exception e) { }
    }

    static void creaCanale(Context c) {
        if (Build.VERSION.SDK_INT < 26) return;
        try {
            Class<?> ch = Class.forName("android.app.NotificationChannel");
            Object canale = ch.getConstructor(String.class, CharSequence.class, int.class).newInstance(CANALE, "Eventi delle mappe", 4 /* IMPORTANCE_HIGH */);
            ch.getMethod("setDescription", String.class).invoke(canale, "Avvisi quando iniziano gli eventi che segui");
            NotificationManager nm = (NotificationManager) c.getSystemService(Context.NOTIFICATION_SERVICE);
            NotificationManager.class.getMethod("createNotificationChannel", ch).invoke(nm, canale);
        } catch (Exception e) { }
    }

    @SuppressWarnings("deprecation")
    static void mostra(Context c, int id, String title, String body) {
        creaCanale(c);
        Notification.Builder b;
        if (Build.VERSION.SDK_INT >= 26) {
            try { b = (Notification.Builder) Notification.Builder.class.getConstructor(Context.class, String.class).newInstance(c, CANALE); }
            catch (Exception e) { b = new Notification.Builder(c); }
        } else {
            b = new Notification.Builder(c);
            b.setPriority(Notification.PRIORITY_HIGH);
            b.setDefaults(Notification.DEFAULT_ALL);
        }
        Intent open = new Intent(c, MainActivity.class).setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        PendingIntent pi = PendingIntent.getActivity(c, 0, open, PendingIntent.FLAG_UPDATE_CURRENT | FLAG_IMMUTABLE);
        int ic = c.getResources().getIdentifier("ic_notif", "drawable", c.getPackageName());
        b.setSmallIcon(ic != 0 ? ic : android.R.drawable.ic_dialog_info)
         .setColor(0xFFF6C329)
         .setContentTitle(title)
         .setContentText(body)
         .setStyle(new Notification.BigTextStyle().bigText(body))
         .setAutoCancel(true)
         .setContentIntent(pi)
         .setCategory(Notification.CATEGORY_EVENT);
        NotificationManager nm = (NotificationManager) c.getSystemService(Context.NOTIFICATION_SERVICE);
        try { nm.notify(id, b.build()); } catch (Exception e) { }
    }
}
