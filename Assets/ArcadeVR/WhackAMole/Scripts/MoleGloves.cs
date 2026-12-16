using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;

namespace ArcadeVR.WhackAMole
{
    // Scene-local visuals. No changes to the shared Starter Assets rig.
    [DefaultExecutionOrder(-250)]
    public sealed class MoleGloves : MonoBehaviour
    {
        public XROrigin rig;
        public GameObject leftPrefab, rightPrefab;
        public Shader gloveShader;
        public Vector3 wristOffset = new Vector3(0,0,-.0298f);
        public Vector3 rotationTrim;
        [Range(3,30)] public float response = 15;
        [Range(.85f,1.15f)] public float handScale=1;

        public void SetDesktop(bool desktop)
        {
            left?.SetDesktop(desktop,rig.Camera.transform);
            right?.SetDesktop(desktop,rig.Camera.transform);
        }
        Hand left, right;
        Material material;

        void Awake()
        {
            material = new Material(gloveShader);
            foreach (var controller in rig.GetComponentsInChildren<ActionBasedController>(true))
            {
                if (controller.name=="Left Controller") left = new Hand(controller,leftPrefab,false,this);
                if (controller.name=="Right Controller") right = new Hand(controller,rightPrefab,true,this);
            }
        }

        void Start()
        {
            right?.BindPointer();
        }

        void Update()
        {
            float blend=1-Mathf.Exp(-response*Time.deltaTime);
            left?.Animate(blend);
            right?.Animate(blend);
        }

        public Vector3 IndexPosition => right.Tip;

        void LateUpdate()
        {
            left?.Refresh();
            right?.Refresh();
        }

        void OnDestroy()
        {
            left?.Dispose();
            right?.Dispose();
            if (material) Destroy(material);
        }

        sealed class Hand
        {
            readonly ActionBasedController controller;
            readonly Animator animator;
            readonly Transform wrist, index, pinky, fingertip, middle;
            readonly SkinnedMeshRenderer mesh;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            readonly InputAction trigger, grip, buttons;
            readonly bool right;
            int pointLayer=-1, thumbLayer=-1;
            RuntimeAnimatorController boundController;
            float pinch, flex, thumb;
            Transform laser;
            int posedFrames;
            bool aligned, desktop;
            readonly Vector3 trackedPosition;
            readonly Quaternion trackedRotation;
            public Vector3 Tip => fingertip.position;

            public void SetDesktop(bool enabled,Transform eye)
            {
                if (desktop==enabled) return;
                desktop=enabled;
                aligned=false;
                posedFrames=0;
                animator.transform.SetParent(enabled ? eye : controller.transform,false);
                animator.transform.localPosition=enabled ? new Vector3(right ? .30f:-.30f,-.189f,.34f) : trackedPosition;
                animator.transform.localRotation=enabled
                    ? Quaternion.Euler(-10,right?-12:12,0)*trackedRotation : trackedRotation;
            }

            public Hand(ActionBasedController device,GameObject source,bool isRight,MoleGloves owner)
            {
                controller=device;
                right=isRight;
                controller.hideControllerModel=true;
                controller.modelPrefab=null;
                if (controller.model) controller.model.gameObject.SetActive(false);

                // Clone just the skeletal subtree. The sample grab scripts, rigidbody
                // and OVR input handlers belong to the prefab root and stay out.
                var skeleton=source.GetComponentInChildren<Animator>(true);
                animator=Object.Instantiate(skeleton,device.transform,false);
                animator.name=right ? "Right glove" : "Left glove";
                animator.transform.localScale=Vector3.one*owner.handScale;
                trackedPosition=animator.transform.localPosition=owner.wristOffset;
                trackedRotation=animator.transform.localRotation=source.transform.localRotation*Quaternion.Euler(owner.rotationTrim);
                animator.gameObject.SetActive(true);
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                foreach (var collider in animator.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
                mesh=animator.GetComponentInChildren<SkinnedMeshRenderer>(true);
                mesh.sharedMaterial=owner.material;
                mesh.enabled=true;
                mesh.updateWhenOffscreen=true;
                var bones=animator.GetComponentsInChildren<Transform>(true);
                Transform Bone(string suffix) => System.Array.Find(bones,t=>t.name==
                    (isRight ? "hands:b_r_" : "hands:b_l_")+suffix);
                wrist=Bone("hand");
                index=Bone("index1");
                middle=Bone("middle1");
                pinky=Bone("pinky1");
                fingertip=Bone("index_ignore") ?? Bone("index3");
                string path=isRight ? "<XRController>{RightHand}/" : "<XRController>{LeftHand}/";
                trigger=new InputAction(binding:path+"trigger");
                grip=new InputAction(binding:path+"grip");
                buttons=new InputAction(binding:path+"primaryButton");
                buttons.AddBinding(path+"secondaryButton");
                buttons.AddBinding(path+"primary2DAxisClick");
                trigger.Enable();
                grip.Enable();
                buttons.Enable();
            }

            public void BindPointer()
            {
                foreach (var ray in controller.GetComponentsInChildren<XRRayInteractor>(true))
                {
                    if (ray.name!="Ray Interactor") continue;
                    var aim=ray.rayOriginTransform ? ray.rayOriginTransform : ray.transform;
                    laser=new GameObject("Index laser").transform;
                    laser.SetParent(aim,false);
                    laser.position=fingertip.position;
                    ray.rayOriginTransform=laser;
                    ray.enableUIInteraction=true;
                    var visual=ray.GetComponent<XRInteractorLineVisual>();
                    if (visual)
                    {
                        visual.overrideInteractorLineOrigin=true;
                        visual.lineOriginTransform=laser;
                        visual.lineOriginOffset=0;
                        visual.setLineColorGradient=true;
                        visual.validColorGradient=Beam(new Color(.08f,.78f,1));
                        visual.invalidColorGradient=Beam(new Color(.04f,.28f,1));
                    }
                    break;
                }
            }

            static Gradient Beam(Color color)
            {
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(color,0),new GradientColorKey(color,1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.7f,1)});
                return gradient;
            }

            public void Animate(float blend)
            {
                // XRI may start with the controller hierarchy inactive. Bind only
                // after the skeleton has been enabled and its graph initialized.
                if (!animator.isActiveAndEnabled || !animator.isInitialized || !animator.runtimeAnimatorController) return;
                if (boundController!=animator.runtimeAnimatorController)
                {
                    boundController=animator.runtimeAnimatorController;
                    pointLayer=animator.GetLayerIndex("Point Layer");
                    thumbLayer=animator.GetLayerIndex("Thumb Layer");
                }
                float squeeze=desktop && right && Mouse.current?.leftButton.isPressed==true ? 1 : trigger.ReadValue<float>();
                pinch=Mathf.Lerp(pinch,squeeze,blend);
                flex=Mathf.Lerp(flex,grip.ReadValue<float>(),blend);
                thumb=Mathf.Lerp(thumb,buttons.IsPressed()?1:0,blend);
                animator.SetFloat("Flex",Mathf.Max(flex,right ? .42f : 0));
                animator.SetFloat("Pinch",pinch);
                if(pointLayer>=0 && pointLayer<animator.layerCount)
                    animator.SetLayerWeight(pointLayer,right ? 1-pinch : (1-flex)*(1-pinch));
                if(thumbLayer>=0 && thumbLayer<animator.layerCount)
                    animator.SetLayerWeight(thumbLayer,(1-thumb)*(1-flex)*.68f);
            }

            public void Refresh()
            {
                if (!mesh || !mesh.gameObject.activeInHierarchy) return;
                var along=(middle.position-wrist.position).normalized;
                var across=Vector3.ProjectOnPlane(index.position-pinky.position,along).normalized;
                block.SetVector("_Wrist",wrist.position);
                block.SetVector("_Along",along);
                block.SetVector("_Across",across);
                mesh.SetPropertyBlock(block);
                // Preserve the controller's aim rotation when the trigger curls the finger.
                if (!laser || desktop) return;
                // Calibrate once on the animated pointing pose, not the FBX bind pose.
                if (!aligned && pinch<.05f && ++posedFrames>=3)
                {
                    Vector3 direction=fingertip.position-index.position;
                    if (direction.sqrMagnitude>.0004f)
                    {
                        animator.transform.rotation=Quaternion.FromToRotation(direction,laser.forward)
                            * animator.transform.rotation;
                        aligned=true;
                    }
                }
                laser.position=fingertip.position;
            }

            public void Dispose()
            {
                trigger.Dispose();
                grip.Dispose();
                buttons.Dispose();
            }
        }
    }
}

