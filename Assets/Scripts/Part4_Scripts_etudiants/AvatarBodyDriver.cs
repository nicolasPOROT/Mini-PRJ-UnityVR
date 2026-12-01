using System.Collections;
using UnityEngine;

// Place le corps de l'avatar sous la tête de l'utilisateur et l'adapte à sa taille.
// Les cibles d'IK (tête, mains) sont des enfants de la caméra et des contrôleurs : elles suivent le tracking seules.
// Update, et non LateUpdate : le corps doit être placé AVANT l'évaluation de l'Animator et du Rig,
// sinon l'avatar affiche la pose de la frame précédente.
[RequireComponent(typeof(Animator))]
public class AvatarBodyDriver : MonoBehaviour
{
    [Header("Tracking")]
    [SerializeField] Transform head;              // Main Camera
    [SerializeField] Transform leftController;    // mesure de l'envergure
    [SerializeField] Transform rightController;
    [SerializeField] Transform floor;             // XR Origin : sa hauteur est celle du sol

    [Header("Avatar")]
    [Tooltip("Position des yeux par rapport à l'os Head, dans le repère de l'avatar, à l'échelle 1 (m).")]
    [SerializeField] Vector3 eyeOffsetFromHeadBone = new Vector3(0f, 0.09f, 0.08f);
    [Tooltip("Task 3. Vide : le corps prend le lacet de la tête.")]
    [SerializeField] TorsoYawSource torso;

    [Header("Calibration")]
    [Tooltip("Délai avant la calibration automatique (s). 0 : pas de calibration automatique.")]
    [SerializeField] float calibrationDelay = 5f;
    [Tooltip("Ajuster l'échelle à la hauteur du casque pendant la calibration. Décochez pour conserver l'échelle de la scène.")]
    [SerializeField] bool scaleToEyeHeight = true;

    Vector3 eyeLocal;       // yeux de l'avatar dans son propre repère, à l'échelle 1 (m)
    float avatarWristSpan;  // distance entre les poignets de l'avatar, à l'échelle 1 (m)

    void Awake()
    {
        // Mesures prises dans la pose du prefab, avant la première évaluation de l'Animator.
        Animator animator = GetComponent<Animator>();
        if (!animator.isHuman || !head || !leftController || !rightController || !floor)
        {
            Debug.LogError("AvatarBodyDriver requiert un avatar Humanoid, la caméra, les deux contrôleurs et le sol.", this);
            enabled = false;
            return;
        }
        Transform headBone = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        Transform rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);

        // InverseTransformPoint renvoie des coordonnées locales : elles ne dépendent pas de l'échelle actuelle.
        eyeLocal = transform.InverseTransformPoint(headBone.position) + eyeOffsetFromHeadBone;
        avatarWristSpan = Vector3.Distance(transform.InverseTransformPoint(leftWrist.position),
                                           transform.InverseTransformPoint(rightWrist.position));
    }

    IEnumerator Start()
    {
        if (calibrationDelay <= 0f) yield break;
        Debug.Log($"Calibration dans {calibrationDelay:0} s : tenez-vous droit, bras tendus à l'horizontale.");
        yield return new WaitForSecondsRealtime(calibrationDelay);
        Calibrate();
    }

    void Update()
    {
        float yaw = torso != null ? torso.CurrentYaw : HeadYaw(head);
        Quaternion bodyRotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 eyeOffset = bodyRotation * (eyeLocal * transform.lossyScale.x);
        transform.SetPositionAndRotation(head.position - eyeOffset, bodyRotation);
    }

    [ContextMenu("Calibrer maintenant")]
    public void Calibrate()
    {
        if (!Application.isPlaying || !isActiveAndEnabled) return;
        float userEyeHeight = head.position.y - floor.position.y;
        if (userEyeHeight <= 0.01f || eyeLocal.y <= 0.01f || avatarWristSpan <= 0.01f)
        {
            Debug.LogWarning("Calibration impossible. Vérifiez le suivi et le sol puis relancez « Calibrer maintenant ».", this);
            return;
        }
        if (scaleToEyeHeight)
            transform.localScale = Vector3.one * (userEyeHeight / eyeLocal.y);
        float scale = transform.lossyScale.x;

        // Contrôle de cohérence : les bras ont-ils la bonne longueur à cette échelle ?
        float userSpan = Vector3.Distance(leftController.position, rightController.position);
        float avatarSpan = avatarWristSpan * scale;
        Debug.Log($"Calibration : yeux à {userEyeHeight:0.00} m, échelle {scale:0.000}. " +
                  $"Envergure des contrôleurs {userSpan:0.00} m, des poignets de l'avatar {avatarSpan:0.00} m " +
                  $"(écart {100f * (userSpan / avatarSpan - 1f):0} %).");
    }

    // Lacet (rotation autour de la verticale) de la tête, en degrés.
    public static float HeadYaw(Transform head)
    {
        Vector3 forward = head.forward;
        // Tête très inclinée vers le bas ou le haut : l'axe vertical de la tête donne une meilleure direction.
        if (Mathf.Abs(forward.y) > 0.9f) forward = -Mathf.Sign(forward.y) * head.up;
        return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
    }
}
