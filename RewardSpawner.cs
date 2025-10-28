using UnityEngine;  // we need this for the basic unity stuff

public class RewardSpawner : MonoBehaviour
{
    [Header("Where to spawn from")]
    public Transform spawnPoint;           // the point where rewards come out from

    [Header("Prefabs to spawn (pick at random)")]
    public GameObject[] rewardPrefabs;     // the reward objects that fly out

    [Header("Burst Settings")]
    public int burstCount = 6;             // how many rewards shoot out at once
    public float spreadRadius = 0.05f;     // how spread apart the rewards spawn

    [Header("Physics")]
    public float upForceMin = 3.0f;        // how weak the up force can be
    public float upForceMax = 6.0f;        // how strong the up force can be
    public float sideForce = 1.5f;         // how much sideways force
    public float torqueMin = 2f;           // how slow the spinning can be
    public float torqueMax = 6f;           // how fast the spinning can be

    [Header("Lifetime")]
    public float autoDestroySeconds = 5f;  // how long rewards exist before disappearing

    [Header("Optional SFX")]
    public AudioSource sfx;                // sound effect when rewards burst out

    public void Burst(int overrideCount = -1)  // makes rewards fly out
    {
        if (spawnPoint == null || rewardPrefabs == null || rewardPrefabs.Length == 0)  // check if we have everything we need
            return;  // stop if something is missing

        if (sfx) sfx.Play();  // play the sound if we have one

        int count = (overrideCount > 0) ? overrideCount : burstCount;  // decide how many rewards to make

        for (int i = 0; i < count; i++)  // loop for each reward
        {
            var prefab = rewardPrefabs[Random.Range(0, rewardPrefabs.Length)];  // pick a random reward
            Vector3 pos = spawnPoint.position +  // calculate where to spawn it
                           new Vector3(Random.Range(-spreadRadius, spreadRadius), 0f,  // random x position
                                       Random.Range(-spreadRadius, spreadRadius));  // random z position
            Quaternion rot = Random.rotation;  // random starting rotation

            GameObject go = Instantiate(prefab, pos, rot);  // create the reward

            var rb = go.GetComponent<Rigidbody>();  // get the physics body
            if (rb != null)  // if it has physics
            {
                float up = Random.Range(upForceMin, upForceMax);  // random up force
                float sideX = Random.Range(-sideForce, sideForce);  // random sideways force
                float sideZ = Random.Range(-sideForce, sideForce);  // random forward/back force
                rb.AddForce(new Vector3(sideX, up, sideZ), ForceMode.Impulse);  // push it in that direction

                Vector3 torque = Random.insideUnitSphere * Random.Range(torqueMin, torqueMax);  // random spinning force
                rb.AddTorque(torque, ForceMode.Impulse);  // make it spin
            }

            Destroy(go, autoDestroySeconds);  // delete reward after some time
        }
    }
}

