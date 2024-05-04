using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class hiscoremain : MonoBehaviour
{
    // Start is called before the first frame update

    public static int hi ;

    public Text hiscore;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        hi = PlayerPrefs.GetInt("HighScore");

        hiscore.text = "" + hi ;
    }
}
