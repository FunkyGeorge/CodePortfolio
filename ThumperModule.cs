using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Behavior;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ThumperModule : NetworkBehaviour, IAbilitySet
{
    [SerializeField] private AbilityModuleConfig abilityConfig;
    private Runner parentController;
    private SurvivorMovement movement;
    private float dodgeCooldown = 0;
    private float dodgeDuration = 0;
    private float skillCooldown = 0;
    private float dodgeCooldownTimer = 0;
    private float skillCooldownTimer = 0;
    [SerializeField] private AudioSource audioSource;

    [DllImport("__Internal")]
    private static extern void GetJSON(string path, string objectName, string callback, string fallback);

    void Awake()
    {
        parentController = gameObject.GetComponentInParent<Runner>();
    }

    public void Initialize()
    {
        movement = gameObject.GetComponentInParent<SurvivorMovement>();
        parentController = gameObject.GetComponentInParent<Runner>();

        if (IsOwner)
        {
            if (!parentController.agentControlled)
            { 
                UIManager.Instance.SetAbilityWidget(abilityConfig.abilityUIPrefab);
            } else
            {
                // Assign behavior graph for ability class
                BehaviorGraphAgent bga = parentController.GetComponent<BehaviorGraphAgent>();
                bga.BlackboardReference.SetVariableValue("abilitySubgraph", abilityConfig.behaviorSubgraph);
            }

            // Assign config variables
            dodgeCooldown = abilityConfig.skillCooldown1;
            dodgeDuration = abilityConfig.skillDuration1;
            skillCooldown = abilityConfig.skillCooldown2;

            transform.parent.gameObject.GetComponent<Runner>().setAbilitySet();

//#if !UNITY_EDITOR
//                // Get cloud configure settings
//                GetJSON("TestConfig", gameObject.name, "OnFirebaseSuccess", "OnFirebaseFailed");
//#endif
        }
    }

    public override void OnNetworkSpawn()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (IsOwner)
        {
            if (dodgeCooldownTimer >= 0)
            {
                dodgeCooldownTimer -= Time.deltaTime;
                
                if (!parentController.agentControlled)
                {
                    UIManager.Instance.RefreshMovementOnWidget(dodgeCooldownTimer / dodgeCooldown);
                }
            }

            if (skillCooldownTimer >= 0)
            {
                skillCooldownTimer -= Time.deltaTime;

                if (!parentController.agentControlled)
                {
                    UIManager.Instance.RefreshUniqueOnWidget(skillCooldownTimer / skillCooldown);
                }
            }
        }
    }

    private void OnFirebaseSuccess(string data)
    {
        TestConfig testConfig = JsonUtility.FromJson<TestConfig>(data);
        dodgeCooldown = testConfig.runnerDashCooldownSecs;
        skillCooldown = testConfig.runnerAbilityCooldownSecs;
    }

    private void OnFirebaseFailed(string error)
    {
        Debug.Log(error);
        GameManager.Instance.CreateAlert(error);
    }

    public bool CanPerformAbility1()
    {
        if (skillCooldownTimer <= 0 && !movement.onHighGround)
        {
            return true;
        }

        return false;
    }

    public void OnPerformAbility1(InputAction.CallbackContext context)
    {

        if (parentController.agentControlled) { return; }
        if (context.performed)
        {
            PerformAbility1();
        }
    }

    public void PerformAbility1()
    {
        if (skillCooldownTimer <= 0)
        {
            if (IsOwner)
            {
                if (movement.onHighGround)
                {
                    GameManager.Instance.CreateAlert("Cannot place thumper on high ground");
                    skillCooldownTimer = 1.5f;
                }
                else
                {
                    SpawnLureServerRPC();
                    PlayAbilitySoundClientRPC();
                    skillCooldownTimer = skillCooldown;
                }
            }
        }
    }

    public bool CanPerformAbility2()
    {
        if (dodgeCooldownTimer <= 0)
        {
            return true;
        }

        return false;
    }

    public void OnPerformAbility2(InputAction.CallbackContext context)
    {
        if (parentController.agentControlled) { return; }
        if (context.performed)
        {
            PerformAbility2();
        }
    }

    public void PerformAbility2()
    {
        if (dodgeCooldownTimer < 0)
        {
            dodgeCooldownTimer = dodgeCooldown;
            movement.StartDodge(dodgeDuration);

            if (IsOwner)
            {
                PlayDashSoundClientRPC();
            }
        }
    }

    [ServerRpc]
    private void SpawnLureServerRPC()
    {
        GameObject lureObject = Instantiate(abilityConfig.skillPrefab2, transform.position, Quaternion.identity);
        lureObject.GetComponent<NetworkObject>().Spawn();
    }

    [ClientRpc]
    private void PlayAbilitySoundClientRPC()
    {
        audioSource.PlayOneShot(abilityConfig.skillSFX2);
    }

    [ClientRpc]
    private void PlayDashSoundClientRPC()
    {
        audioSource.PlayOneShot(abilityConfig.skillSFX1);
    }
}
