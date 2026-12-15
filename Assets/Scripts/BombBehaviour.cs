using UnityEngine;

public class BombBehaviour : SliceableObject
{
    protected GameManager gm;
    protected override void OnEnable()
    {
        base.OnEnable();
        if (gm == null)
        {
            gm = FindFirstObjectByType<GameManager>();
        }
    }
    
    public override void IsSliced()
    {
        AudioSource.PlayClipAtPoint(sliceAudioClip, transform.position); 
        if (gm != null) gm.LoseLife();
    }
}
