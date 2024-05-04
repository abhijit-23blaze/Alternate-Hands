using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class swordscript : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

   
    void Update()
    {
        
    }
    private void OnTriggerEnter(Collider other) {

        // if (other.gameObject.tag =="Meme")
        // {
        //     ScoreManager.score11 += 1;

        //     Debug.Log("Hit");
        // }

        ScoreManager.score11 += 5;

            Debug.Log("Hit");

        
        
    }
}
