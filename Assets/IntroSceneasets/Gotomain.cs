using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement ;


public class Gotomain : MonoBehaviour
{
    // Start is called before the first frame update
    public void Playgame(){
        ScoreManager.score11 = 0;

        SceneManager.LoadScene(0);
        
    }
     

}
