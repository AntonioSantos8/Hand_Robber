using UnityEngine;

/// <summary>
/// Marca um objeto (e tudo dentro dele) pra ficar fora do save de "objetos ligados/desligados".
/// Use em UI montada por código no começo do jogo, como o menu de pause: senão, salvar com ele
/// aberto faz o load abrir o menu sozinho.
/// </summary>
[DisallowMultipleComponent]
public class ExcludeFromSave : MonoBehaviour
{
}
