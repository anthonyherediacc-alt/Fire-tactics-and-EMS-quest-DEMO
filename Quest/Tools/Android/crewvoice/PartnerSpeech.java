package training.ems;
import android.app.Activity;
import android.content.Intent;
import android.os.Build;
import android.os.Bundle;
import android.speech.RecognitionListener;
import android.speech.RecognizerIntent;
import android.speech.SpeechRecognizer;
import java.util.ArrayList;

public final class PartnerSpeech {
    public interface Reply { void finished(String status, String text); }
    private static SpeechRecognizer current;
    private static int generation;

    public static void listen(Activity activity, Reply reply) {
        activity.runOnUiThread(() -> {
            clear();
            final int request = generation;
            try {
                if (Build.VERSION.SDK_INT < 31 || !SpeechRecognizer.isOnDeviceRecognitionAvailable(activity)) {
                    reply.finished("unavailable", ""); return;
                }
                current = SpeechRecognizer.createOnDeviceSpeechRecognizer(activity);
                current.setRecognitionListener(new RecognitionListener() {
                    private void finish(String status,String text) {
                        if(request!=generation)return;
                        clear();reply.finished(status,text);
                    }
                    public void onResults(Bundle results) {
                        ArrayList<String> alternatives=results.getStringArrayList(SpeechRecognizer.RESULTS_RECOGNITION);
                        finish("ok", alternatives==null||alternatives.isEmpty()?"":alternatives.get(0));
                    }
                    public void onError(int code) { finish("error",""); }
                    public void onReadyForSpeech(Bundle b) {}
                    public void onBeginningOfSpeech() {}
                    public void onRmsChanged(float v) {}
                    public void onBufferReceived(byte[] b) {}
                    public void onEndOfSpeech() {}
                    public void onPartialResults(Bundle b) {}
                    public void onEvent(int type,Bundle b) {}
                });
                Intent i=new Intent(RecognizerIntent.ACTION_RECOGNIZE_SPEECH);
                i.putExtra(RecognizerIntent.EXTRA_LANGUAGE_MODEL,RecognizerIntent.LANGUAGE_MODEL_FREE_FORM);
                i.putExtra(RecognizerIntent.EXTRA_LANGUAGE,"en-US");i.putExtra(RecognizerIntent.EXTRA_PARTIAL_RESULTS,false);
                current.startListening(i);
            } catch(RuntimeException ex){ clear();reply.finished("unavailable",""); }
        });
    }
    public static void cancel(Activity activity) { activity.runOnUiThread(PartnerSpeech::clear); }
    private static void clear() {
        generation++;
        if(current!=null){SpeechRecognizer old=current;current=null;old.destroy();}
    }
}
