using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace EMS.Training
{
    // Input is suppressed as soon as a two-finger chord starts, not after the hold.
    [DefaultExecutionOrder(-9000)]
    public sealed class EMSStationRecall : MonoBehaviour
    {
        const float HoldSeconds=.8f;
        EMSTrainingController owner;
        EMSWorldInterface station;
        InputSystemUIInputModule input;
        UnityEngine.UI.GraphicRaycaster raycaster;
        bool inputWasEnabled,raycasterWasEnabled,chord,cancelled,fired,requested;
        float holdStarted;
        Vector2 firstStart,secondStart;
        int firstId,secondId,releaseFrame;
        public bool InputBlocked {get;private set;}
        public int RecallCount {get;private set;}
        public void Initialize(EMSTrainingController controller,EMSWorldInterface world)
        {owner=controller;station=world;input=EventSystem.current?EventSystem.current.GetComponent<InputSystemUIInputModule>():null;raycaster=GetComponent<UnityEngine.UI.GraphicRaycaster>();}
        public static int ActiveTouches()
        {
            int count=0;var screen=Touchscreen.current;if(screen!=null)foreach(var touch in screen.touches)if(touch.press.isPressed)count++;
            return count;
        }
        public void RequestRecall(){requested=true;}
        void BlockInput()
        {
            if(InputBlocked)return;
            InputBlocked=true;inputWasEnabled=input&&input.enabled;raycasterWasEnabled=raycaster&&raycaster.enabled;
            // OnDisable resets the UI module's held pointer state. A release after
            // moving the panel cannot click the button that used to be underneath it.
            if(inputWasEnabled)input.enabled=false;
            if(raycasterWasEnabled)raycaster.enabled=false;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        void RestoreInput()
        {
            if(!InputBlocked)return;
            if(input&&inputWasEnabled)input.enabled=true;
            if(raycaster&&raycasterWasEnabled)raycaster.enabled=true;
            InputBlocked=false;chord=cancelled=fired=false;
        }
        void Update()
        {
            if(!owner||!station)return;
            if(Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame)requested=true;
            int count=ActiveTouches();
            if(count>=2)
            {
                BlockInput();releaseFrame=0;
                if(count!=2){cancelled=true;return;}
                var screen=Touchscreen.current;
                UnityEngine.InputSystem.Controls.TouchControl first=null,second=null;
                foreach(var touch in screen.touches)if(touch.press.isPressed){if(first==null)first=touch;else {second=touch;break;}}
                if(!chord)
                {
                    chord=true;holdStarted=Time.unscaledTime;firstStart=first.position.ReadValue();secondStart=second.position.ReadValue();
                    firstId=first.touchId.ReadValue();secondId=second.touchId.ReadValue();
                }
                float travel=Mathf.Max(12,Mathf.Min(Screen.width,Screen.height)*.035f);
                if(first.touchId.ReadValue()!=firstId||second.touchId.ReadValue()!=secondId||Vector2.Distance(firstStart,first.position.ReadValue())>travel||Vector2.Distance(secondStart,second.position.ReadValue())>travel)cancelled=true;
                if(!cancelled&&!fired&&Time.unscaledTime-holdStarted>=HoldSeconds)requested=true;
            }
            else if(chord&&!fired)cancelled=true;
            if(requested)
            {
                requested=false;BlockInput();station.BringToCamera();RecallCount++;fired=true;releaseFrame=0;
            }
            bool mouseHeld=Mouse.current!=null&&Mouse.current.leftButton.isPressed;
            if(InputBlocked&&count==0&&!mouseHeld)
            {
                if(releaseFrame==0)releaseFrame=Time.frameCount;
                if(Time.frameCount-releaseFrame>=2)RestoreInput();
            }
        }
        void OnDisable(){RestoreInput();}
    }
}
