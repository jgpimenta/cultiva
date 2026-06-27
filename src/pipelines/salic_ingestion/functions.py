def somar(a, b):
    return a + b

def minha_funcao(*args):
    print(args)
    print(type(args))
    return args

def cria_chave():
    """
    Cria uma chave única para cada registro.
    """
    import os
    import base64
    print(base64.urlsafe_b64encode(os.urandom(32)).decode('utf-8'))
    
if __name__ == "__main__":
	print(somar(1, 2))