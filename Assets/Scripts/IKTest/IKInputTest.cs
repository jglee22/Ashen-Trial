
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public sealed class IKInputTest : MonoBehaviour
{
    [SerializeField] private TwoBoneIKConstraint rightHandIK;
    [SerializeField] private Key toggleKey = Key.E;
    [SerializeField, Min(0.05f)]
    private float blendDuration = 0.35f;

    private bool isIKActive;

    private void Awake()
    {
        if (rightHandIK == null)
        {
            Debug.LogError("Right Hand IK가 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }

        rightHandIK.weight = 0f;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
        {
            isIKActive = !isIKActive;
        }

        float targetWeight = isIKActive ? 1f : 0f;
        float blendStep = Time.deltaTime / blendDuration;

        rightHandIK.weight = Mathf.MoveTowards(
            rightHandIK.weight,
            targetWeight,
            blendStep
        );
    }
}
