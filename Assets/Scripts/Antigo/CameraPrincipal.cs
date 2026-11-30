using UnityEngine;

public class CameraPrincipal : MonoBehaviour
{
    [Header("Configurações da Câmera")]
    public Transform Personagem;
    public Vector3 Deslocamento;
    public float mover_fundo;

    // Update is called once per frame
    void LateUpdate()
    {
        if (Personagem != null)
        {
            Vector3 pos = new Vector3(Personagem.position.x + Deslocamento.x, Deslocamento.y, Deslocamento.z);
            transform.position = pos;
        }
        
    }

 }
