def somar(a, b):
    return a + b

def minha_funcao(*args):
    print(args)
    print(type(args))
    return args
    
if __name__ == "__main__":
	print(somar(1, 2))