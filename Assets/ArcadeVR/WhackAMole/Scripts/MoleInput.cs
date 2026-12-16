using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;
using UnityEngine.XR;

namespace ArcadeVR.WhackAMole
{
    public sealed class MoleInput
    {
        readonly WhackAMoleGameManager game;
        readonly Camera eye;
        readonly MoleGloves hands;
        readonly XRRayInteractor ray;
        readonly ActionBasedController controller;
        readonly InputAction pause=new InputAction("Pause",InputActionType.Button,"<XRController>{RightHand}/secondaryButton");
        readonly MonoBehaviour driver;
        readonly XRInteractorLineVisual[] lines;
        readonly bool desktop;
        bool placed;
        const float SwingTime=.18f;
        float swing;
        Vector3 impact, departure;
        GameObject sim;
        bool MouseMode => desktop && (!sim || !sim.activeSelf);
        public MoleInput(WhackAMoleGameManager owner,XROrigin origin,MoleGloves gloves)
        {
            game=owner;
            hands=gloves;
            eye=origin.Camera;
            eye.nearClipPlane=.035f;
            foreach(var provider in origin.transform.root.GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled=false;
            controller=origin.GetComponentsInChildren<ActionBasedController>(true).First(c=>c.name=="Right Controller");
            ray=controller.GetComponentsInChildren<XRRayInteractor>(true).First(c=>c.name=="Ray Interactor");
            ray.enableUIInteraction=true;
            lines=origin.GetComponentsInChildren<XRInteractorLineVisual>(true);
            pause.Enable();
            driver=eye.GetComponents<MonoBehaviour>().FirstOrDefault(b=>b.GetType().Name=="TrackedPoseDriver");
            desktop=(Application.isEditor || !Application.isMobilePlatform) &&
                !UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            Configure();
        }
        void Configure()
        {
            placed=false;
            hands.SetDesktop(MouseMode);
            foreach(var line in lines) line.enabled=!MouseMode;
            if(driver) driver.enabled=!MouseMode;
            if(MouseMode)
            {
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                eye.fieldOfView=65;
                eye.transform.SetPositionAndRotation(Vector3.up*1.65f,Quaternion.Euler(18,0,0));
            }
        }
        public void Poll()
        {
            var k=Keyboard.current;
            if(Application.isEditor && desktop && k!=null && k.f6Key.wasPressedThisFrame)
            {
                if(!sim) sim=Object.Instantiate(game.simulator);
                else sim.SetActive(!sim.activeSelf);
                Configure();
            }
            if(pause.WasPressedThisFrame() || (k!=null && k.escapeKey.wasPressedThisFrame)) game.TogglePause();
            if(!placed || (k!=null && k.rKey.wasPressedThisFrame && MouseMode))
            {
                var head=eye.transform;
                game.Room.root.SetPositionAndRotation(head.position-Vector3.up*game.drop,
                    Quaternion.Euler(0,head.eulerAngles.y,0));
                placed=MouseMode || (Time.timeSinceLevelLoad>.8f && head.position.y>.25f);
                Physics.SyncTransforms();
            }
        }
        public void Aim(float dt,bool reset)
        {
            var hammer=game.Room.hammer;
            if(reset) swing=0;
            if(game.Round.Mode==ScreenMode.Paused) return;
            bool mouse=MouseMode;
            bool playing=game.Round.Mode==ScreenMode.Playing;
            hammer.gameObject.SetActive(playing || swing>0);
            if(!hammer.gameObject.activeSelf) return;
            if(mouse && Mouse.current==null) return;
            var aim=ray.rayOriginTransform ? ray.rayOriginTransform : ray.transform;
            Ray beam=mouse ? eye.ScreenPointToRay(Mouse.current.position.ReadValue()) : new Ray(aim.position,aim.forward);
            bool click=mouse ? Mouse.current.leftButton.wasPressedThisFrame : controller.uiPressAction.action.WasPressedThisFrame();
            int target=-1;
            float closest=6;
            for(int i=0;i<9;i++)
            {
                var hole=game.Room.holes[i];
                if(hole.sensor.enabled && hole.sensor.Raycast(beam,out var hit,closest))
                {
                    target=i;
                    closest=hit.distance;
                }
            }
            var orientation=Quaternion.LookRotation(beam.direction);
            var rest=mouse ? beam.GetPoint(.58f)+orientation*new Vector3(.095f,-.135f,0)
                : controller.transform.position+orientation*new Vector3(0,0,.045f);
            // Resolve the hit on the press edge. A new press redirects even a moving mallet.
            if(playing && click && target>=0 && game.Strike(target))
            {
                departure=swing>0 ? hammer.position : rest;
                impact=game.Room.holes[target].anchor.position+Vector3.up*.17f;
                swing=SwingTime;
                if(!mouse) controller.SendHapticImpulse(.46f,.075f);
            }
            swing=Mathf.Max(0,swing-dt);
            float t=1-swing/SwingTime;
            const float contact=.38f;
            float reach=t<contact ? Mathf.SmoothStep(0,1,t/contact) : Mathf.SmoothStep(1,0,(t-contact)/(1-contact));
            var rotation=Quaternion.Slerp(orientation*Quaternion.Euler(22,0,-24),
                game.Room.root.rotation*Quaternion.Euler(88,0,-12),reach);
            float scale=Mathf.Lerp(mouse ? .55f : 1,1,reach);
            // The centre of the head is 22 cm above the handle pivot.
            Vector3 grip=impact-rotation*Vector3.up*(.22f*scale);
            hammer.SetPositionAndRotation(Vector3.Lerp(t<contact?departure:rest,grip,reach),rotation);
            hammer.localScale=Vector3.one*scale;
        }
        public void Dispose()=>pause.Dispose();
    }
}
