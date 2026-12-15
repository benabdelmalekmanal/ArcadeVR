using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;
using Device = UnityEngine.XR.InputDevices;
using Usage = UnityEngine.XR.CommonUsages;

namespace ArcadeVR.ColorRun
{
    [System.Serializable]
    public class PlayerTileDetector
    {
        [Range(.14f,.6f)] public float stepSeconds = .28f;
        [Range(15,90)] public float snapDegrees = 30;
        [Range(5,50)] public float aimDistance = 24;
        [Range(.5f,1.2f)] public float arrivalGrace = .85f;
        [SerializeField] ActionBasedController leftHand, rightHand;
        [SerializeField] XRRayInteractor pointer;
        XRInteractorLineVisual[] lines;
        XRInteractorLineVisual menuLine;
        LineRenderer beam;
        Material beamMaterial;
        GameObject cursor;
        InputAction pauseAction;
        XRUIInputModule uiInput;
        ArcadeGloves gloves;
        [Range(.04f,.18f)] public float cursorDiameter=.085f;
        [Range(.02f,.5f)] public float mouseSensitivity=.15f;
        public bool Desktop => desktop;

        public bool PausePressed()
        {
            var k=Keyboard.current;
            return desktop ? k!=null && (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)
                : pauseAction.WasPressedThisFrame();
        }
        [Range(.2f,.95f)] public float deadZone = .55f;

        XROrigin rig;
        TileGridManager grid;
        Transform eye;
        Vector3 start, end;
        float step, pitch;
        bool turning, pressed, desktop;
        public bool Simulating { get; private set; }
        GameObject simulator;
        Vector3 desktopPosition;
        MonoBehaviour poseDriver;

        public void ToggleSimulator(GameObject prefab)
        {
            if (!Application.isEditor || !prefab || (!desktop && !Simulating)) return;
            Simulating=!Simulating;
            desktop=!Simulating;
            if (poseDriver) poseDriver.enabled=Simulating;
            if (!simulator) simulator=Object.Instantiate(prefab);
            simulator.SetActive(Simulating);
            ConfigureInputMode();
            if (desktop)
            {
                eye.localPosition=desktopPosition;
                eye.localRotation=Quaternion.Euler(pitch,0,0);
            }
        }

        void ConfigureInputMode()
        {
            // The desktop pointer is dispatched once by ColorRunUIManager.
            uiInput.enableMouseInput=false;
            uiInput.enableXRInput=!desktop;
            pointer.gameObject.SetActive(!desktop);
            pointer.enabled=!desktop;
            if (desktop)
            {
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
            }
            pressed=turning=false;
        }

        public void Configure(XROrigin origin)
        {
            foreach (var controller in origin.GetComponentsInChildren<ActionBasedController>(true))
            {
                if (controller.name=="Left Controller") leftHand=controller;
                if (controller.name=="Right Controller") rightHand=controller;
            }
            if (!leftHand || !rightHand)
                throw new System.InvalidOperationException("Color Run requires both XR controller transforms.");
            foreach (var ray in rightHand.GetComponentsInChildren<XRRayInteractor>(true))
                if (ray.name=="Ray Interactor") pointer=ray;
            if (!pointer || rightHand.uiPressAction.action==null)
                throw new System.InvalidOperationException("Right UI ray or UI Press action missing.");
        }

        public void Init(XROrigin origin, TileGridManager floor, Material neon)
        {
            Configure(origin);
            rig = origin;
            var root=origin.transform.root;
            uiInput=root.GetComponentInChildren<XRUIInputModule>(true);
            // The grid owns movement. Do not let the starter rig switch the
            // right ray to teleport mode when the stick is used to turn.
            foreach (var modality in root.GetComponentsInChildren<XRInputModalityManager>(true))
                modality.enabled=false;
            foreach (var manager in root.GetComponentsInChildren<ActionBasedControllerManager>(true))
                manager.enabled=false;
            foreach (var hand in new[]{leftHand,rightHand})
            {
                hand.gameObject.SetActive(true);
                hand.enableInputTracking=true;
                hand.enableInputActions=true;
                hand.hideControllerModel=true;
                foreach (var interactor in hand.GetComponentsInChildren<XRBaseControllerInteractor>(true))
                    interactor.hideControllerOnSelect=false;
            }
            pointer.enableUIInteraction=true;
            pointer.lineType=XRRayInteractor.LineType.StraightLine;
            pointer.maxRaycastDistance=aimDistance;
            rightHand.uiPressAction.action.Enable();
            lines=origin.GetComponentsInChildren<XRInteractorLineVisual>(true);
            menuLine=pointer.GetComponent<XRInteractorLineVisual>();
            ShowingRays(true);
            beam=new GameObject("Color Run | Aim").AddComponent<LineRenderer>();
            beam.transform.SetParent(origin.transform,false);
            beamMaterial=new Material(neon);
            beam.sharedMaterial=beamMaterial;
            gloves=Object.FindObjectOfType<ArcadeGloves>();
            pauseAction=new InputAction("Pause",InputActionType.Button,"<XRController>{RightHand}/secondaryButton");
            pauseAction.Enable();
            cursor=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cursor.name="Tile cursor";
            cursor.GetComponent<Collider>().enabled=false;
            cursor.GetComponent<Renderer>().sharedMaterial=beamMaterial;
            cursor.transform.SetParent(origin.transform,false);
            cursor.transform.localScale=Vector3.one*cursorDiameter;
            cursor.SetActive(false);
            beam.widthMultiplier=.014f;
            beam.enabled=false;
            grid = floor;
            eye = rig.Camera.transform;
            foreach (var p in rig.transform.root.GetComponentsInChildren<LocomotionProvider>(true))
                p.enabled = false;
            desktop = (Application.isEditor || !Application.isMobilePlatform) &&
                !XRSettings.isDeviceActive && !Device.GetDeviceAtXRNode(XRNode.Head).isValid;
            ConfigureInputMode();
            if (desktop)
            {
                foreach (var b in eye.GetComponents<MonoBehaviour>())
                    if (b.GetType().Name == "TrackedPoseDriver") { poseDriver=b; b.enabled=false; }
                desktopPosition = eye.localPosition = Vector3.up * (1.65f - eye.parent.position.y);
            }
            Reset();
        }

        public void Reset()
        {
            step = 0;
            if (desktop) rig.transform.rotation = Quaternion.identity;
            rig.transform.position = Vector3.zero;
            rig.transform.position -= Vector3.ProjectOnPlane(eye.position,Vector3.up);
            Place(grid.Size/2*grid.Size+grid.Size/2);
            if (desktop) eye.localRotation = Quaternion.Euler(pitch = 0,0,0);
        }

        public void Place(int cell)
        {
            step = 0;
            var target = new Vector3(cell%grid.Size-grid.Center,0,cell/grid.Size-grid.Center)*grid.pitch;
            rig.transform.position += target - Vector3.ProjectOnPlane(eye.position,Vector3.up);
            start = end = rig.transform.position;
        }

        public int Cell()
        {
            int Index(float v) => Mathf.Clamp(Mathf.FloorToInt(v/grid.pitch+grid.Center+.5f),0,grid.Size-1);
            return Index(eye.position.z)*grid.Size + Index(eye.position.x);
        }

        public void ShowingMenu(bool visible)
        {
            beam.enabled=false;
            cursor.SetActive(false);
            ShowingRays(visible);
        }

        void ShowingRays(bool visible)
        {
            foreach (var line in lines) line.enabled=!desktop && visible && line==menuLine;
        }

        public void Dispose()
        {
            pauseAction?.Dispose();
            if (beamMaterial) Object.Destroy(beamMaterial);
        }

        int Aim(DynamicColorController board)
        {
            beam.enabled=false;
            cursor.SetActive(false);
            bool pointingAtPause=!desktop && pointer.TryGetCurrentUIRaycastResult(out var uiHit) && uiHit.gameObject;
            if (pointingAtPause) return -1;
            if (!desktop && !Simulating && (!rightHand.isActiveAndEnabled || !Device.GetDeviceAtXRNode(XRNode.RightHand).isValid))
                return -1;
            var origin=pointer.rayOriginTransform ? pointer.rayOriginTransform : pointer.transform;
            Ray ray=desktop && Mouse.current!=null
                ? rig.Camera.ScreenPointToRay(Mouse.current.position.ReadValue())
                : new Ray(origin.position,origin.forward);
            if (ray.direction.y>=-.001f) return -1;
            float t=(.035f-ray.origin.y)/ray.direction.y;
            if (t<=0 || t>aimDistance) return -1;
            Vector3 hit=ray.GetPoint(t);
            int cell=DynamicColorController.CellAt(hit.x,hit.z,grid.pitch,grid.Size);
            if (cell<0) return -1;
            bool valid=board.CanTarget(cell) && cell!=Cell();
            beam.enabled=true;
            beamMaterial.SetColor("_BaseColor", valid ? new Color(1.4f,1.8f,2f) : grid.red);
            beam.positionCount=valid?7:2;
            cursor.transform.position=hit;
            cursor.SetActive(true);
            beam.SetPosition(0,desktop ? gloves.IndexPosition : ray.origin);
            beam.SetPosition(1,hit);
            if (!valid) return -1;
            var center=grid.surfaces[cell].transform.position+Vector3.up*.04f;
            float r=grid.pitch*.44f;
            for (int i=0;i<5;i++)
                beam.SetPosition(i+2,center+new Vector3((i%4<2)?r:-r,0,(i%4==0 || i%4==3)?r:-r));
            return cell;
        }

        public int Move(DynamicColorController board)
        {
            var right = Device.GetDeviceAtXRNode(XRNode.RightHand);
            Device.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(Usage.primary2DAxis,out Vector2 axis);
            right.TryGetFeatureValue(Usage.primary2DAxis,out Vector2 turn);
            right.TryGetFeatureValue(Usage.primaryButton,out bool button);
            if (Simulating)
            {
                foreach (var device in InputSystem.devices)
                {
                    if (!(device is XRSimulatedController simulated)) continue;
                    foreach (var usage in simulated.usages)
                    {
                        if (usage==UnityEngine.InputSystem.CommonUsages.LeftHand)
                            axis=simulated.primary2DAxis.ReadValue();
                        if (usage==UnityEngine.InputSystem.CommonUsages.RightHand)
                        {
                            turn=simulated.primary2DAxis.ReadValue();
                            button=simulated.primaryButton.isPressed;
                        }
                    }
                }
            }
            float yaw = 0;
            if (desktop && Keyboard.current is Keyboard k)
            {
                axis.x = (k.dKey.isPressed?1:0) - (k.aKey.isPressed||k.qKey.isPressed?1:0);
                axis.y = (k.wKey.isPressed||k.zKey.isPressed?1:0) - (k.sKey.isPressed?1:0);
                button = k.spaceKey.isPressed;
                turn.x = (k.rightArrowKey.isPressed?1:0) - (k.leftArrowKey.isPressed?1:0);
                if (Mouse.current is Mouse m && m.rightButton.isPressed)
                {
                    Vector2 delta = m.delta.ReadValue()*mouseSensitivity;
                    yaw = delta.x;
                    pitch = Mathf.Clamp(pitch-delta.y,-70,85);
                    eye.localRotation = Quaternion.Euler(pitch,0,0);
                }
            }
            if (!turning && Mathf.Abs(turn.x)>deadZone) yaw += Mathf.Sign(turn.x)*snapDegrees;
            turning = Mathf.Abs(turn.x)>deadZone*.75f;
            if (yaw != 0)
            {
                Vector3 before = rig.transform.position;
                rig.transform.RotateAround(eye.position,Vector3.up,yaw);
                Vector3 correction = rig.transform.position-before;
                start += correction;
                end += correction;
            }
            int target=Aim(board);
            if (menuLine) menuLine.enabled=!desktop && !beam.enabled;
            bool click = desktop && Mouse.current?.leftButton.wasPressedThisFrame == true;
            bool travel = target >= 0 && (click || (button && !pressed));
            pressed = button;
            if (travel) { cursor.SetActive(false); beam.enabled=false; return target; }
            if (step <= 0 && axis.magnitude > deadZone)
            {
                Vector3 dir = Quaternion.Euler(0,eye.eulerAngles.y,0)*new Vector3(axis.x,0,axis.y).normalized;
                int cell = Cell();
                int next=DynamicColorController.StepCell(cell,grid.Size,dir.x,dir.z);
                int x=next%grid.Size, z=next/grid.Size;
                start = end;
                end += new Vector3((x-grid.Center)*grid.pitch-eye.position.x,0,(z-grid.Center)*grid.pitch-eye.position.z);
                step = stepSeconds;
            }
            step = Mathf.Max(0,step-Time.deltaTime);
            rig.transform.position = Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,1-step/stepSeconds));
            return -1;
        }
    }
}
