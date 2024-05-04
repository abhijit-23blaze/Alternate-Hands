using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class ScoreManager : MonoBehaviour
{

    public Text scoretext11 ;
    // public Text hiscore;
    public static int score11 ;

    public static int hiscore11;

    // Start is called before the first frame update
    void Start()
    {
        if (PlayerPrefs.HasKey("HighScore"))
        {
            hiscore11 = PlayerPrefs.GetInt("HighScore");
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (score11 > hiscore11 )
        {
            hiscore11 = score11;
            PlayerPrefs.SetInt("HighScore", hiscore11);
        }

        // hiscore.text = "" + hiscore11;

        scoretext11.text = "" + score11 ;
    }
}
