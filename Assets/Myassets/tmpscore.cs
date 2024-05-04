using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class tmpscore : MonoBehaviour
{

    public Text scoretext11 ;

    public Text hiscore;
    

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        hiscore.text = "" + ScoreManager.hiscore11;
        scoretext11.text = "" + ScoreManager.score11 ;
    }
}
