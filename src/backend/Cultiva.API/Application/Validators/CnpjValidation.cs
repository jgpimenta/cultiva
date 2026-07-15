using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Cultiva.API.Application.Validators
{
    public class CnpjValidationAttribute : ValidationAttribute
    {
        public CnpjValidationAttribute()
        {
            ErrorMessage = "CNPJ inválido.";
        }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return true; // Permite que outros atributos como [Required] lidem com campos vazios
            }

            string cnpj = value.ToString().ToUpper();
            cnpj = Regex.Replace(cnpj, "[^0-9A-Z]", ""); // Remove caracteres não alfanuméricos (., /, -, espaços, etc.)

            if (cnpj.Length != 14)
            {
                return false;
            }

            // Verifica se todos os caracteres são iguais (ex: 11111111111111 ou AAAAAAAAAAAAAA)
            if (new string(cnpj[0], 14) == cnpj)
            {
                return false;
            }

            int[] multiplicador1 = new int[12] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] multiplicador2 = new int[13] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

            string baseCnpj = cnpj.Substring(0, 12);
            int soma = 0;

            for (int i = 0; i < 12; i++)
            {
                soma += ObterValorCaractere(baseCnpj[i]) * multiplicador1[i];
            }

            int resto = soma % 11;
            int digito1 = resto < 2 ? 0 : 11 - resto;

            string baseComDigito1 = baseCnpj + digito1.ToString();
            soma = 0;

            for (int i = 0; i < 13; i++)
            {
                soma += ObterValorCaractere(baseComDigito1[i]) * multiplicador2[i];
            }

            resto = soma % 11;
            int digito2 = resto < 2 ? 0 : 11 - resto;

            string digitoVerificador = digito1.ToString() + digito2.ToString();

            return cnpj.EndsWith(digitoVerificador);
        }

        private int ObterValorCaractere(char caractere)
        {
            // Conforme Instrução Normativa RFB nº 2.229/2024, o valor de cada
            // caractere corresponde ao seu código ASCII subtraído de 48.
            // Dígitos '0'-'9' resultam em 0-9; letras 'A'-'Z' resultam em 17-42.
            return caractere - 48;
        }
    }
}
