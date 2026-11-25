using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming
{
    /// <summary>Uses a fist-aligned palm attachment for this sword only, restoring the normal prop grip on release.</summary>
    public sealed class ArenaSwordGrabInteractable : XRGrabInteractable
    {
        XRBaseControllerInteractor holder;Transform originalAttach;
        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            var controller=args.interactorObject as XRBaseControllerInteractor;
            var hands=controller?controller.GetComponentInParent<ControllerHandVisuals>():null;
            var grip=hands?hands.SwordPalmGrip(controller.transform):null;
            if(controller&&grip){holder=controller;originalAttach=controller.attachTransform;controller.attachTransform=grip;}
            base.OnSelectEntering(args);
        }
        protected override void OnSelectExiting(SelectExitEventArgs args)
        {
            base.OnSelectExiting(args);
            RestoreAttach();
        }
        void RestoreAttach(){if(holder)holder.attachTransform=originalAttach;holder=null;originalAttach=null;}
        protected override void OnDestroy(){RestoreAttach();base.OnDestroy();}
    }
}
