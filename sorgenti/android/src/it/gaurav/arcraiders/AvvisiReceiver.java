package it.gaurav.arcraiders;

import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;

public class AvvisiReceiver extends BroadcastReceiver {
    static final String AZIONE = "it.gaurav.arcraiders.AVVISO";

    @Override
    public void onReceive(Context c, Intent i) {
        String a = i.getAction();
        if (AZIONE.equals(a)) {
            Avvisi.mostra(c, i.getIntExtra("id", 2000), i.getStringExtra("title"), i.getStringExtra("body"));
        } else if (Intent.ACTION_BOOT_COMPLETED.equals(a) || "android.intent.action.MY_PACKAGE_REPLACED".equals(a)) {
            Avvisi.ripristina(c);
        }
    }
}
