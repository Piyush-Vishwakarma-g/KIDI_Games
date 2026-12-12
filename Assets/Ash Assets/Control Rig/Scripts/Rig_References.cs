using UnityEngine;
using UnityEditor;
using UnityEngine.Animations.Rigging;

namespace ControlRig
{
    public class Rig_References : MonoBehaviour
    {
        public MultiParentConstraint hipRig;
        public TwistChainConstraint spineRig;
        public TwoBoneIKConstraint RightLegRig;
        public TwoBoneIKConstraint LeftLegRig;
        public TwoBoneIKConstraint RightHandRig;
        public TwoBoneIKConstraint LeftHandRig;
        public MultiAimConstraint headRig;

        private Transform rightHandFollowTarget;
        private Vector3 rightHandFollowOffset;
        private Vector3 originalRightHandTargetPosition;
        private Quaternion originalRightHandTargetRotation;
        private Quaternion rightHandFollowRotation;
        private float originalRightHandWeight;
        private bool rightHandFollowActive;
        private Transform leftHandFollowTarget;
        private Vector3 leftHandFollowOffset;
        private Vector3 originalLeftHandTargetPosition;
        private Quaternion originalLeftHandTargetRotation;
        private Quaternion leftHandFollowRotation;
        private float originalLeftHandWeight;
        private bool leftHandFollowActive;

        public void BeginRightHandFollow(Transform target, Vector3 localOffset)
        {
            if (RightHandRig == null || RightHandRig.data.target == null)
            {
                Debug.LogWarning("Right hand IK target is not assigned.", this);
                return;
            }

            if (!rightHandFollowActive)
            {
                originalRightHandTargetPosition = RightHandRig.data.target.position;
                originalRightHandTargetRotation = RightHandRig.data.target.rotation;
                rightHandFollowRotation = RightHandRig.data.target.rotation;
                originalRightHandWeight = RightHandRig.weight;
            }

            rightHandFollowTarget = target;
            rightHandFollowOffset = localOffset;
            RightHandRig.weight = 1f;
            rightHandFollowActive = true;
            UpdateRightHandFollow();
        }

        public void EndRightHandFollow()
        {
            if (!rightHandFollowActive || RightHandRig == null || RightHandRig.data.target == null)
            {
                return;
            }

            rightHandFollowTarget = null;
            RightHandRig.data.target.position = originalRightHandTargetPosition;
            RightHandRig.data.target.rotation = originalRightHandTargetRotation;
            RightHandRig.weight = originalRightHandWeight;
            rightHandFollowActive = false;
        }

        public void BeginLeftHandFollow(Transform target, Vector3 localOffset)
        {
            if (LeftHandRig == null || LeftHandRig.data.target == null)
            {
                Debug.LogWarning("Left hand IK target is not assigned.", this);
                return;
            }

            if (!leftHandFollowActive)
            {
                originalLeftHandTargetPosition = LeftHandRig.data.target.position;
                originalLeftHandTargetRotation = LeftHandRig.data.target.rotation;
                leftHandFollowRotation = LeftHandRig.data.target.rotation;
                originalLeftHandWeight = LeftHandRig.weight;
            }

            leftHandFollowTarget = target;
            leftHandFollowOffset = localOffset;
            LeftHandRig.weight = 1f;
            leftHandFollowActive = true;
            UpdateLeftHandFollow();
        }

        public void EndLeftHandFollow()
        {
            if (!leftHandFollowActive || LeftHandRig == null || LeftHandRig.data.target == null)
            {
                return;
            }

            leftHandFollowTarget = null;
            LeftHandRig.data.target.position = originalLeftHandTargetPosition;
            LeftHandRig.data.target.rotation = originalLeftHandTargetRotation;
            LeftHandRig.weight = originalLeftHandWeight;
            leftHandFollowActive = false;
        }

        public void SetHandsRelaxed()
        {
            EndRightHandFollow();
            EndLeftHandFollow();

            if (RightHandRig != null)
            {
                RightHandRig.weight = 0f;
                if (RightHandRig.data.target != null && RightHandRig.data.tip != null)
                {
                    RightHandRig.data.target.position = RightHandRig.data.tip.position;
                    RightHandRig.data.target.rotation = RightHandRig.data.tip.rotation;
                }
            }

            if (LeftHandRig != null)
            {
                LeftHandRig.weight = 0f;
                if (LeftHandRig.data.target != null && LeftHandRig.data.tip != null)
                {
                    LeftHandRig.data.target.position = LeftHandRig.data.tip.position;
                    LeftHandRig.data.target.rotation = LeftHandRig.data.tip.rotation;
                }
            }
        }

        private void LateUpdate()
        {
            if (rightHandFollowActive)
            {
                UpdateRightHandFollow();
            }
            if (leftHandFollowActive)
            {
                UpdateLeftHandFollow();
            }
        }

        private void UpdateRightHandFollow()
        {
            if (!rightHandFollowActive || RightHandRig == null ||
                RightHandRig.data.target == null || rightHandFollowTarget == null)
            {
                return;
            }

            RightHandRig.data.target.position =
                rightHandFollowTarget.TransformPoint(rightHandFollowOffset);
            RightHandRig.data.target.rotation = rightHandFollowRotation;
        }

        private void UpdateLeftHandFollow()
        {
            if (!leftHandFollowActive || LeftHandRig == null ||
                LeftHandRig.data.target == null || leftHandFollowTarget == null)
            {
                return;
            }

            LeftHandRig.data.target.position =
                leftHandFollowTarget.TransformPoint(leftHandFollowOffset);
            LeftHandRig.data.target.rotation = leftHandFollowRotation;
        }
    }
}
