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
        float swing;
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
            if(pause.WasPressedThisFrame() || (k!=null && k.escapeKey.wasPressedThisFrame)) game.Round.Toggle();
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
            hammer.gameObject.SetActive(game.Round.Mode==ScreenMode.Playing);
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
            if(click)
            {
                swing=.18f;
                if(target>=0 && game.Strike(target) && !mouse) controller.SendHapticImpulse(.46f,.075f);
            }
            swing=Mathf.Max(0,swing-dt);
            float angle=Mathf.Sin(swing*Mathf.PI/.18f);
            var orientation=Quaternion.LookRotation(beam.direction);
            hammer.position=mouse ? beam.GetPoint(.58f)+orientation*new Vector3(.095f,-.135f,0)
                : controller.transform.position+orientation*new Vector3(0,0,.045f);
            hammer.rotation=orientation*Quaternion.Euler(22+65*angle,0,-24);
            hammer.localScale=Vector3.one*(mouse ? .55f : 1);
        }
        public void Dispose()=>pause.Dispose();
    }
}
